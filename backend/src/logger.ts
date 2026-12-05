import type { AppConfig } from "./config.js";

type Level = AppConfig["logLevel"];
const ORDER: Record<Level, number> = { debug: 10, info: 20, warn: 30, error: 40 };

export interface Logger {
  debug(message: string, fields?: Record<string, unknown>): void;
  info(message: string, fields?: Record<string, unknown>): void;
  warn(message: string, fields?: Record<string, unknown>): void;
  error(message: string, fields?: Record<string, unknown>): void;
}

/**
 * Small structured logger. It never receives image bytes or the API key, so
 * there is nothing secret to redact: callers log ids, statuses and timings only.
 */
export function createLogger(level: Level, sink: (line: string) => void = console.log): Logger {
  const threshold = ORDER[level];
  const write = (lvl: Level, message: string, fields?: Record<string, unknown>): void => {
    if (ORDER[lvl] < threshold) return;
    const record = { level: lvl, time: new Date().toISOString(), message, ...fields };
    sink(JSON.stringify(record));
  };
  return {
    debug: (m, f) => write("debug", m, f),
    info: (m, f) => write("info", m, f),
    warn: (m, f) => write("warn", m, f),
    error: (m, f) => write("error", m, f),
  };
}
