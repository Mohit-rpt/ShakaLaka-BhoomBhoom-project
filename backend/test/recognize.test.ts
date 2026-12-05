import assert from "node:assert/strict";
import { once } from "node:events";
import { mkdtemp, rm, writeFile } from "node:fs/promises";
import type { AddressInfo } from "node:net";
import { tmpdir } from "node:os";
import path from "node:path";
import { test } from "node:test";
import { createApp } from "../src/app.js";
import { createCatalog, loadCatalog } from "../src/catalog.js";
import type { CharacterEntry } from "../src/catalog.js";
import { loadConfig } from "../src/config.js";
import type { AppConfig } from "../src/config.js";
import type { RawVisionAnswer, VisionClient, VisionRequest } from "../src/gemini.js";
import { parseAnswerJson } from "../src/gemini.js";
import { sniffImageType } from "../src/imageValidation.js";
import { createLogger } from "../src/logger.js";
import { RecognitionService, mapAnswer } from "../src/recognition.js";

const SILENT = createLogger("error", () => {});
const FIXTURE: CharacterEntry[] = [
  { id: "friendly-dragon", displayName: "Dragon" },
  { id: "sleepy-cat", displayName: "Cat" },
];

// A real PNG signature; the bytes are not a full image, which is enough for
// validation and lets the fake model stand in for Gemini.
const PNG = Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), Buffer.alloc(64, 1)]);

class FakeVision implements VisionClient {
  readonly model = "fake-model";
  calls = 0;
  lastRequest: VisionRequest | null = null;
  constructor(private readonly impl: (request: VisionRequest) => Promise<RawVisionAnswer> | RawVisionAnswer) {}
  async recognise(request: VisionRequest): Promise<RawVisionAnswer> {
    this.calls++;
    this.lastRequest = request;
    return await this.impl(request);
  }
}

interface Started {
  baseUrl: string;
  vision: FakeVision;
  close: () => Promise<void>;
}

async function start(
  vision: FakeVision,
  overrides: Partial<AppConfig> = {},
  characters: CharacterEntry[] = FIXTURE,
): Promise<Started> {
  const config: AppConfig = {
    ...loadConfig({}),
    geminiApiKey: "test-key-not-a-real-secret",
    rateLimitMax: 100,
    ...overrides,
  };
  const catalog = createCatalog(characters, 1);
  const service = new RecognitionService(vision, catalog, config, SILENT);
  const app = createApp({ config, catalog, service, logger: SILENT });
  const server = app.listen(0, "127.0.0.1");
  await once(server, "listening");
  const { port } = server.address() as AddressInfo;
  return {
    baseUrl: `http://127.0.0.1:${port}`,
    vision,
    close: () =>
      new Promise<void>((resolve, reject) => server.close((error) => (error ? reject(error) : resolve()))),
  };
}

function drawingForm(content: Buffer = PNG, type = "image/png"): FormData {
  const form = new FormData();
  form.set("image", new Blob([new Uint8Array(content)], { type }), "drawing.png");
  return form;
}

test("GET /health reports status, version and catalog size", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })));
  try {
    const response = await fetch(`${server.baseUrl}/health`);
    assert.equal(response.status, 200);
    const body = (await response.json()) as Record<string, unknown>;
    assert.equal(body.status, "ok");
    assert.equal(body.version, "1.0.0");
    assert.equal(body.characters, 2);
    assert.equal(body.recognitionConfigured, true);
  } finally {
    await server.close();
  }
});

test("missing drawing is rejected as invalid_image", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })));
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, { method: "POST", body: new FormData() });
    assert.equal(response.status, 400);
    const body = (await response.json()) as Record<string, unknown>;
    assert.equal(body.code, "invalid_image");
    assert.equal(typeof body.requestId, "string");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("declared non-image type is rejected as unsupported_media", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })));
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(PNG, "text/plain"),
    });
    assert.equal(response.status, 415);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "unsupported_media");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("bytes that are not an image are rejected even when declared PNG", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })));
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(Buffer.from("this is not a drawing at all"), "image/png"),
    });
    assert.equal(response.status, 400);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "invalid_image");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("an oversized drawing is rejected before reaching the model", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })), { maxImageBytes: 1024 });
  try {
    const big = Buffer.concat([PNG, Buffer.alloc(4096, 2)]);
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(big),
    });
    assert.equal(response.status, 400);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "invalid_image");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("a recognized drawing returns the model's catalog id and alternatives", async () => {
  let seen: VisionRequest | null = null;
  const server = await start(
    new FakeVision((request) => {
      seen = request;
      return {
        matches: [
          { characterId: "friendly-dragon", label: "dragon", confidence: 0.82 },
          { characterId: "sleepy-cat", label: "cat", confidence: 0.41 },
          { characterId: "made-up-id", label: "unicorn", confidence: 0.2 },
        ],
      };
    }),
  );
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      headers: { "x-request-id": "test-request-0001" },
      body: drawingForm(),
    });
    assert.equal(response.status, 200);
    const body = (await response.json()) as Record<string, unknown>;
    assert.deepEqual(body, {
      requestId: "test-request-0001",
      characterId: "friendly-dragon",
      confidence: 0.82,
      label: "dragon",
      alternatives: [{ characterId: "sleepy-cat", confidence: 0.41 }],
      source: "gemini",
      fallback: false,
    });
    assert.ok(seen !== null);
    assert.equal((seen as VisionRequest).mimeType, "image/png");
    assert.equal((seen as VisionRequest).characters.length, 2);
  } finally {
    await server.close();
  }
});

test("an unknown id that matches a catalog name is remapped and flagged as fallback", async () => {
  const server = await start(
    new FakeVision(() => ({ matches: [{ characterId: "unknown-id", label: "cat", confidence: 0.7 }] })),
  );
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(),
    });
    assert.equal(response.status, 200);
    const body = (await response.json()) as Record<string, unknown>;
    assert.equal(body.characterId, "sleepy-cat");
    assert.equal(body.source, "catalog");
    assert.equal(body.fallback, true);
  } finally {
    await server.close();
  }
});

test("a model answer that maps to nothing returns 422 unrecognized", async () => {
  const server = await start(
    new FakeVision(() => ({ matches: [{ characterId: "spaceship", label: "spaceship", confidence: 0.9 }] })),
  );
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(),
    });
    assert.equal(response.status, 422);
    const body = (await response.json()) as Record<string, unknown>;
    assert.equal(body.code, "unrecognized");
    assert.equal(typeof body.requestId, "string");
  } finally {
    await server.close();
  }
});

test("a model failure becomes 502 upstream_error with no internal detail", async () => {
  const server = await start(
    new FakeVision(() => {
      throw new Error("socket hang up at https://internal.example/secret");
    }),
  );
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(),
    });
    assert.equal(response.status, 502);
    const body = (await response.json()) as Record<string, unknown>;
    assert.equal(body.code, "upstream_error");
    assert.equal(JSON.stringify(body).includes("internal.example"), false);
    assert.equal(JSON.stringify(body).includes("stack"), false);
  } finally {
    await server.close();
  }
});

test("a missing API key answers 502 without calling the model", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })), { geminiApiKey: null });
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(),
    });
    assert.equal(response.status, 502);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "upstream_error");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("an empty catalog answers 422 without calling the model", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })), {}, []);
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/recognize`, {
      method: "POST",
      body: drawingForm(),
    });
    assert.equal(response.status, 422);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "unrecognized");
    assert.equal(server.vision.calls, 0);
  } finally {
    await server.close();
  }
});

test("requests beyond the limit answer 429 rate_limited", async () => {
  const server = await start(
    new FakeVision(() => ({ matches: [{ characterId: "sleepy-cat", label: "cat", confidence: 0.5 }] })),
    { rateLimitMax: 1 },
  );
  try {
    const first = await fetch(`${server.baseUrl}/api/v1/recognize`, { method: "POST", body: drawingForm() });
    assert.equal(first.status, 200);
    const second = await fetch(`${server.baseUrl}/api/v1/recognize`, { method: "POST", body: drawingForm() });
    assert.equal(second.status, 429);
    assert.equal(((await second.json()) as Record<string, unknown>).code, "rate_limited");
  } finally {
    await server.close();
  }
});

test("unknown routes answer 404 in the contract's shape", async () => {
  const server = await start(new FakeVision(() => ({ matches: [] })));
  try {
    const response = await fetch(`${server.baseUrl}/api/v1/nope`);
    assert.equal(response.status, 404);
    assert.equal(((await response.json()) as Record<string, unknown>).code, "not_found");
  } finally {
    await server.close();
  }
});

test("sniffImageType recognises PNG and JPEG and rejects anything else", () => {
  assert.equal(sniffImageType(PNG), "image/png");
  assert.equal(sniffImageType(Buffer.from([0xff, 0xd8, 0xff, 0xe0, 0x00])), "image/jpeg");
  assert.equal(sniffImageType(Buffer.from("<html>")), null);
  assert.equal(sniffImageType(Buffer.alloc(0)), null);
});

test("parseAnswerJson accepts fenced JSON and rejects malformed answers", () => {
  const fenced = parseAnswerJson('```json\n{"matches":[{"characterId":"sleepy-cat","label":"cat","confidence":0.4}]}\n```');
  assert.equal(fenced?.matches.length, 1);
  assert.equal(parseAnswerJson("not json"), null);
  assert.equal(parseAnswerJson('{"nope":true}'), null);
});

test("mapAnswer clamps confidence, dedupes and sorts", () => {
  const catalog = createCatalog(FIXTURE, 1);
  const candidates = mapAnswer(catalog, {
    matches: [
      { characterId: "sleepy-cat", label: "cat", confidence: 3 },
      { characterId: "SLEEPY-CAT", label: "cat", confidence: 0.2 },
      { characterId: "friendly-dragon", label: "dragon", confidence: -1 },
    ],
  });
  assert.deepEqual(
    candidates.map((c) => [c.entry.id, c.confidence]),
    [
      ["sleepy-cat", 1],
      ["friendly-dragon", 0],
    ],
  );
});

test("loadCatalog ignores entries without a licence and tolerates a missing file", async () => {
  const dir = await mkdtemp(path.join(tmpdir(), "shaka-catalog-"));
  try {
    const file = path.join(dir, "catalog.json");
    await writeFile(
      file,
      JSON.stringify({
        version: 1,
        characters: [
          { id: "sleepy-cat", displayName: "Cat", file: "cat.glb", license: "CC0-1.0" },
          { id: "no-license", displayName: "Nope", file: "nope.glb" },
        ],
      }),
    );
    const catalog = await loadCatalog(file);
    assert.deepEqual(
      catalog.characters.map((c) => c.id),
      ["sleepy-cat"],
    );
    assert.equal(catalog.warnings.length, 1);
    assert.equal(catalog.findByName("Cat")?.id, "sleepy-cat");

    const missing = await loadCatalog(path.join(dir, "absent.json"));
    assert.equal(missing.isEmpty, true);
    assert.equal(missing.warnings.length, 1);
  } finally {
    await rm(dir, { recursive: true, force: true });
  }
});
