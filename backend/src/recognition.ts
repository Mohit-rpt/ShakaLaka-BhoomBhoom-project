import type { CatalogState, CharacterEntry } from "./catalog.js";
import type { AppConfig } from "./config.js";
import { ApiError } from "./errors.js";
import type { Logger } from "./logger.js";
import type { RawVisionAnswer, VisionClient } from "./gemini.js";

export interface RecogniseInput {
  image: Buffer;
  mimeType: "image/png" | "image/jpeg";
  locale?: string;
  requestId: string;
}

export interface RecognitionResult {
  requestId: string;
  characterId: string;
  confidence: number;
  label: string;
  alternatives: Array<{ characterId: string; confidence: number }>;
  source: "gemini" | "catalog";
  fallback: boolean;
}

interface Candidate {
  entry: CharacterEntry;
  confidence: number;
  label: string;
  /** True when the model named a real id; false when we had to remap by name. */
  byId: boolean;
}

/**
 * Turns a model answer into an id that exists in the app's catalog.
 *
 * Two mapping paths, both honest about their certainty:
 *  - `gemini`: the model named a catalog id, so confidence is its own.
 *  - `catalog`: the model named something unknown but its label matches a
 *    catalog name, so the answer is remapped and flagged `fallback: true`.
 */
export function mapAnswer(catalog: CatalogState, answer: RawVisionAnswer): Candidate[] {
  const candidates: Candidate[] = [];

  for (const raw of answer.matches) {
    const rawId = typeof raw.characterId === "string" ? raw.characterId.trim() : "";
    const label = typeof raw.label === "string" && raw.label.trim() !== "" ? raw.label.trim() : rawId;
    const confidence = clampConfidence(raw.confidence);

    const entry = rawId === "" ? undefined : catalog.get(rawId);
    if (entry) {
      candidates.push({ entry, confidence, label: label === "" ? entry.displayName : label, byId: true });
      continue;
    }

    // The model may describe the right creature with a name we know but an id we do not.
    const byName = /^[A-Za-z0-9 _-]+$/.test(label) ? catalog.findByName(label) : undefined;
    if (byName) {
      candidates.push({ entry: byName, confidence, label, byId: false });
    }
  }

  const seen = new Set<string>();
  const unique: Candidate[] = [];
  for (const candidate of candidates.sort((a, b) => b.confidence - a.confidence)) {
    const key = candidate.entry.id.toLowerCase();
    if (seen.has(key)) continue;
    seen.add(key);
    unique.push(candidate);
  }
  return unique;
}

function clampConfidence(value: unknown): number {
  const number = typeof value === "number" ? value : Number(value);
  if (!Number.isFinite(number)) return 0;
  return Math.min(1, Math.max(0, Math.round(number * 1000) / 1000));
}

export class RecognitionService {
  constructor(
    private readonly vision: VisionClient,
    private readonly catalog: CatalogState,
    private readonly config: AppConfig,
    private readonly logger: Logger,
  ) {}

  async recognise(input: RecogniseInput): Promise<RecognitionResult> {
    const started = Date.now();

    if (this.catalog.isEmpty) {
      this.logger.warn("recognition skipped: catalog is empty", { requestId: input.requestId });
      throw ApiError.unrecognized(
        "No characters are installed yet, so the drawing cannot be matched to one.",
      );
    }

    if (this.config.geminiApiKey === null) {
      this.logger.warn("recognition skipped: GEMINI_API_KEY is not set", { requestId: input.requestId });
      throw ApiError.upstream("Recognition is not configured on this server yet.");
    }

    let answer: RawVisionAnswer;
    try {
      answer = await this.vision.recognise({
        image: input.image,
        mimeType: input.mimeType,
        locale: input.locale,
        characters: this.catalog.characters,
      });
    } catch (error) {
      // Always surface the contract's upstream_error, never a provider or stack detail.
      const detail = error instanceof ApiError ? error.code : "unexpected";
      this.logger.error("recognition call failed", {
        requestId: input.requestId,
        durationMs: Date.now() - started,
        detail,
        reason: error instanceof Error ? error.message : String(error),
      });
      throw ApiError.upstream("The drawing service is unavailable right now.");
    }

    const candidates = mapAnswer(this.catalog, answer);
    const best = candidates[0];
    if (!best) {
      this.logger.info("recognition found no catalog match", {
        requestId: input.requestId,
        durationMs: Date.now() - started,
        matches: answer.matches.length,
      });
      throw ApiError.unrecognized("We could not tell which creature that is yet. Try drawing it bigger.");
    }

    const result: RecognitionResult = {
      requestId: input.requestId,
      characterId: best.entry.id,
      confidence: best.confidence,
      label: best.label,
      alternatives: candidates.slice(1, 4).map((c) => ({ characterId: c.entry.id, confidence: c.confidence })),
      source: best.byId ? "gemini" : "catalog",
      fallback: !best.byId,
    };

    this.logger.info("recognition matched", {
      requestId: input.requestId,
      durationMs: Date.now() - started,
      characterId: result.characterId,
      confidence: result.confidence,
      source: result.source,
      fallback: result.fallback,
    });

    return result;
  }
}
