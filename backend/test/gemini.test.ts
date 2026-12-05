import assert from "node:assert/strict";
import { createServer } from "node:http";
import type { AddressInfo } from "node:net";
import { once } from "node:events";
import { test } from "node:test";
import { loadConfig } from "../src/config.js";
import type { AppConfig } from "../src/config.js";
import { ApiError } from "../src/errors.js";
import { GeminiVisionClient } from "../src/gemini.js";
import { createLogger } from "../src/logger.js";

const SILENT = createLogger("error", () => {});
const IMAGE = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 1, 2, 3]);

interface Captured {
  method: string;
  url: string;
  headers: Record<string, string | string[] | undefined>;
  body: string;
}

/**
 * A local stand-in for generativelanguage.googleapis.com. It proves the exact
 * request this client sends (auth header, model path, inline image, JSON mode)
 * without needing a real key or network access.
 */
async function withStandInGemini(
  status: number,
  reply: unknown,
  run: (baseUrl: string, captured: Captured[]) => Promise<void>,
): Promise<void> {
  const captured: Captured[] = [];
  const server = createServer((req, res) => {
    const chunks: Buffer[] = [];
    req.on("data", (chunk: Buffer) => chunks.push(chunk));
    req.on("end", () => {
      captured.push({
        method: req.method ?? "",
        url: req.url ?? "",
        headers: req.headers,
        body: Buffer.concat(chunks).toString("utf8"),
      });
      res.writeHead(status, { "content-type": "application/json" });
      res.end(JSON.stringify(reply));
    });
  });
  server.listen(0, "127.0.0.1");
  await once(server, "listening");
  const { port } = server.address() as AddressInfo;
  try {
    await run(`http://127.0.0.1:${port}/v1beta`, captured);
  } finally {
    await new Promise<void>((resolve) => server.close(() => resolve()));
  }
}

function configFor(baseUrl: string): AppConfig {
  return {
    ...loadConfig({}),
    geminiBaseUrl: baseUrl,
    geminiApiKey: "unit-test-key",
    geminiModel: "test-vision-model",
  };
}

test("Gemini client sends the key in a header, the inline image and JSON mode", async () => {
  const answer = {
    candidates: [
      {
        content: {
          parts: [{ text: '{"matches":[{"characterId":"sleepy-cat","label":"cat","confidence":0.66}]}' }],
        },
      },
    ],
  };

  await withStandInGemini(200, answer, async (baseUrl, captured) => {
    const client = new GeminiVisionClient(configFor(baseUrl), SILENT);
    const result = await client.recognise({
      image: IMAGE,
      mimeType: "image/png",
      characters: [{ id: "sleepy-cat", displayName: "Cat" }],
    });

    assert.deepEqual(result.matches, [{ characterId: "sleepy-cat", label: "cat", confidence: 0.66 }]);

    const request = captured[0];
    assert.ok(request, "the client must make exactly one request");
    assert.equal(request.method, "POST");
    assert.equal(request.url, "/v1beta/models/test-vision-model:generateContent");
    assert.equal(request.headers["x-goog-api-key"], "unit-test-key");
    assert.equal(request.headers["content-type"], "application/json");

    const body = JSON.parse(request.body) as {
      contents: Array<{ parts: Array<Record<string, unknown>> }>;
      generationConfig: Record<string, unknown>;
    };
    const parts = body.contents[0]?.parts ?? [];
    assert.equal(typeof parts[0]?.text, "string");
    assert.deepEqual(parts[1], { inlineData: { mimeType: "image/png", data: IMAGE.toString("base64") } });
    assert.equal(body.generationConfig.responseMimeType, "application/json");
    assert.equal(request.body.includes("sleepy-cat"), true, "the prompt must list catalog ids");

    // The key belongs in the request header only; it must never be echoed in the answer.
    assert.equal(JSON.stringify(result).includes("unit-test-key"), false);
  });
});

test("Gemini client turns a provider error into upstream_error without leaking the body", async () => {
  await withStandInGemini(403, { error: { message: "API key not valid for project secret-project" } }, async (baseUrl) => {
    const client = new GeminiVisionClient(configFor(baseUrl), SILENT);
    await assert.rejects(
      () =>
        client.recognise({
          image: IMAGE,
          mimeType: "image/png",
          characters: [{ id: "sleepy-cat", displayName: "Cat" }],
        }),
      (error: unknown) => {
        assert.ok(error instanceof ApiError);
        assert.equal(error.code, "upstream_error");
        assert.equal(error.message.includes("secret-project"), false);
        return true;
      },
    );
  });
});

test("Gemini client refuses to call the provider without a key", async () => {
  const client = new GeminiVisionClient(
    { ...configFor("http://127.0.0.1:1/v1beta"), geminiApiKey: null },
    SILENT,
  );
  await assert.rejects(
    () =>
      client.recognise({
        image: IMAGE,
        mimeType: "image/png",
        characters: [{ id: "sleepy-cat", displayName: "Cat" }],
      }),
    (error: unknown) => error instanceof ApiError && error.code === "upstream_error",
  );
});
