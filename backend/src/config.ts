import path from "node:path";

/**
 * All tunables come from the environment so nothing secret or machine-specific
 * is compiled into the build. Malformed values fail loudly at startup instead of
 * producing a server that silently misbehaves.
 */
export interface AppConfig {
  readonly version: string;
  readonly port: number;
  readonly geminiApiKey: string | null;
  readonly geminiModel: string;
  readonly geminiBaseUrl: string;
  readonly geminiTimeoutMs: number;
  readonly maxImageBytes: number;
  readonly rateLimitWindowMs: number;
  readonly rateLimitMax: number;
  readonly catalogPath: string;
  readonly logLevel: "debug" | "info" | "warn" | "error";
}

export const API_VERSION = "1.0.0";

function str(env: NodeJS.ProcessEnv, name: string, fallback: string): string {
  const value = env[name];
  return value === undefined || value.trim() === "" ? fallback : value.trim();
}

function int(env: NodeJS.ProcessEnv, name: string, fallback: number, min: number, max: number): number {
  const raw = env[name];
  if (raw === undefined || raw.trim() === "") return fallback;
  const value = Number(raw);
  if (!Number.isInteger(value) || value < min || value > max) {
    throw new Error(`${name} must be an integer between ${min} and ${max} (received "${raw}")`);
  }
  return value;
}

export function loadConfig(env: NodeJS.ProcessEnv = process.env): AppConfig {
  const logLevelRaw = str(env, "LOG_LEVEL", "info");
  if (!["debug", "info", "warn", "error"].includes(logLevelRaw)) {
    throw new Error(`LOG_LEVEL must be one of debug, info, warn, error (received "${logLevelRaw}")`);
  }

  const baseUrl = str(env, "GEMINI_BASE_URL", "https://generativelanguage.googleapis.com/v1beta").replace(/\/+$/, "");
  if (!/^https?:\/\//.test(baseUrl)) {
    throw new Error("GEMINI_BASE_URL must start with http:// or https://");
  }

  const model = str(env, "GEMINI_MODEL", "gemini-2.5-flash");
  if (!/^[A-Za-z0-9._-]+$/.test(model)) {
    throw new Error(`GEMINI_MODEL "${model}" is not a valid model id`);
  }

  // The catalog is the single source of truth shared with the Unity app.
  const catalogPath = path.resolve(
    process.cwd(),
    str(env, "CHARACTER_CATALOG_PATH", "../Assets/StreamingAssets/Characters/catalog.json"),
  );

  const key = str(env, "GEMINI_API_KEY", "");
  if (key !== "" && !/^[A-Za-z0-9._\-]+$/.test(key)) {
    throw new Error("GEMINI_API_KEY contains characters that cannot be a Google API key");
  }

  return {
    version: API_VERSION,
    port: int(env, "PORT", 8080, 1, 65535),
    geminiApiKey: key === "" ? null : key,
    geminiModel: model,
    geminiBaseUrl: baseUrl,
    geminiTimeoutMs: int(env, "GEMINI_TIMEOUT_MS", 15000, 1000, 60000),
    maxImageBytes: int(env, "MAX_IMAGE_BYTES", 4 * 1024 * 1024, 1024, 20 * 1024 * 1024),
    rateLimitWindowMs: int(env, "RATE_LIMIT_WINDOW_MS", 60_000, 1000, 3_600_000),
    rateLimitMax: int(env, "RATE_LIMIT_MAX", 20, 1, 10_000),
    catalogPath,
    logLevel: logLevelRaw as AppConfig["logLevel"],
  };
}

export const SUPPORTED_IMAGE_TYPES = ["image/png", "image/jpeg"] as const;
