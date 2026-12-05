import type { AppConfig } from "./config.js";
import type { CharacterEntry } from "./catalog.js";
import { ApiError } from "./errors.js";
import type { Logger } from "./logger.js";

export interface RawMatch {
  characterId?: unknown;
  label?: unknown;
  confidence?: unknown;
}

export interface RawVisionAnswer {
  matches: RawMatch[];
}

export interface VisionRequest {
  image: Buffer;
  mimeType: "image/png" | "image/jpeg";
  locale?: string;
  characters: ReadonlyArray<CharacterEntry>;
}

export interface VisionClient {
  readonly model: string;
  recognise(request: VisionRequest): Promise<RawVisionAnswer>;
}

export class GeminiVisionClient implements VisionClient {
  constructor(
    private readonly config: AppConfig,
    private readonly logger: Logger,
    private readonly fetchImpl: typeof fetch = fetch,
  ) {}

  get model(): string {
    return this.config.geminiModel;
  }

  async recognise(request: VisionRequest): Promise<RawVisionAnswer> {
    const apiKey = this.config.geminiApiKey;
    if (apiKey === null) {
      throw ApiError.upstream("Recognition is not configured on this server yet.");
    }

    const url = `${this.config.geminiBaseUrl}/models/${encodeURIComponent(this.config.geminiModel)}:generateContent`;
    const body = {
      contents: [
        {
          role: "user",
          parts: [
            { text: buildPrompt(request.characters, request.locale) },
            { inlineData: { mimeType: request.mimeType, data: request.image.toString("base64") } },
          ],
        },
      ],
      generationConfig: {
        temperature: 0.2,
        maxOutputTokens: 512,
        responseMimeType: "application/json",
        responseSchema: {
          type: "object",
          properties: {
            matches: {
              type: "array",
              items: {
                type: "object",
                properties: {
                  characterId: { type: "string" },
                  label: { type: "string" },
                  confidence: { type: "number" },
                },
                required: ["characterId", "label", "confidence"],
              },
            },
          },
          required: ["matches"],
        },
      },
      safetySettings: [
        { category: "HARM_CATEGORY_HARASSMENT", threshold: "BLOCK_ONLY_HIGH" },
        { category: "HARM_CATEGORY_HATE_SPEECH", threshold: "BLOCK_ONLY_HIGH" },
        { category: "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold: "BLOCK_ONLY_HIGH" },
        { category: "HARM_CATEGORY_DANGEROUS_CONTENT", threshold: "BLOCK_ONLY_HIGH" },
      ],
    };

    let response: Response;
    try {
      response = await this.fetchImpl(url, {
        method: "POST",
        headers: {
          "content-type": "application/json",
          // The key travels only from this server to Google; it is never part of a client response.
          "x-goog-api-key": apiKey,
        },
        body: JSON.stringify(body),
        signal: AbortSignal.timeout(this.config.geminiTimeoutMs),
      });
    } catch (error) {
      const name = (error as Error)?.name;
      if (name === "TimeoutError" || name === "AbortError") {
        throw ApiError.upstream("The drawing service took too long to answer.", error);
      }
      throw ApiError.upstream("The drawing service could not be reached.", error);
    }

    if (!response.ok) {
      const detail = await safeReadText(response);
      this.logger.warn("gemini request failed", {
        status: response.status,
        model: this.config.geminiModel,
        detail: detail.slice(0, 300),
      });
      throw ApiError.upstream("The drawing service is unavailable right now.");
    }

    let payload: unknown;
    try {
      payload = await response.json();
    } catch (error) {
      throw ApiError.upstream("The drawing service returned an unreadable answer.", error);
    }

    const text = extractText(payload);
    if (text === null) {
      const blocked = (payload as { promptFeedback?: { blockReason?: string } })?.promptFeedback?.blockReason;
      this.logger.warn("gemini returned no text", { blockReason: blocked ?? null });
      throw ApiError.upstream("The drawing service did not return an answer.");
    }

    const parsed = parseAnswerJson(text);
    if (parsed === null) {
      this.logger.warn("gemini answer was not the expected JSON", { preview: text.slice(0, 200) });
      throw ApiError.upstream("The drawing service gave an answer we could not read.");
    }
    return parsed;
  }
}

export function buildPrompt(characters: ReadonlyArray<CharacterEntry>, locale?: string): string {
  const list = characters.map((c) => `- id: ${c.id} | name: ${c.displayName}`).join("\n");
  const language = locale && /^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$/.test(locale) ? locale : "en";
  return [
    "You help a drawing app for young children (ages 4-8) recognise what they drew.",
    "The image is a child's drawing on a transparent or white background, made with crayon, marker or pencil.",
    "Shapes are often rough, oversized, oddly coloured or incomplete. Judge the intent, not the art skill.",
    "",
    "Choose the best matches from these available characters. You may only use ids from this list:",
    list,
    "",
    "Rules:",
    "- Return at most 3 matches, most likely first.",
    "- characterId must be copied exactly from the list. Never invent an id.",
    "- confidence is a number from 0 to 1 for how well the drawing matches that character.",
    "- label is a short noun naming what you saw, written in language \"" + language + "\".",
    "- If the drawing is not a creature at all (a house, letters, a scribble), return an empty matches array.",
    "- If two characters are plausible, include both with honest confidences.",
    "",
    'Answer as JSON: {"matches":[{"characterId":"...","label":"...","confidence":0.0}]}',
  ].join("\n");
}

function extractText(payload: unknown): string | null {
  const candidates = (payload as { candidates?: unknown })?.candidates;
  if (!Array.isArray(candidates) || candidates.length === 0) return null;
  const parts = (candidates[0] as { content?: { parts?: unknown } })?.content?.parts;
  if (!Array.isArray(parts)) return null;
  const chunks: string[] = [];
  for (const part of parts) {
    const text = (part as { text?: unknown })?.text;
    if (typeof text === "string" && text.trim() !== "") chunks.push(text);
  }
  return chunks.length === 0 ? null : chunks.join("\n");
}

export function parseAnswerJson(text: string): RawVisionAnswer | null {
  const cleaned = text
    .trim()
    .replace(/^```(?:json)?\s*/i, "")
    .replace(/\s*```$/, "")
    .trim();

  let value: unknown;
  try {
    value = JSON.parse(cleaned);
  } catch {
    return null;
  }

  if (typeof value !== "object" || value === null) return null;
  const matches = (value as { matches?: unknown }).matches;
  if (!Array.isArray(matches)) return null;
  return { matches: matches.filter((m): m is RawMatch => typeof m === "object" && m !== null) };
}

async function safeReadText(response: Response): Promise<string> {
  try {
    return await response.text();
  } catch {
    return "";
  }
}
