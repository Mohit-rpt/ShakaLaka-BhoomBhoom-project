import "dotenv/config";
import { createApp } from "./app.js";
import { loadCatalog } from "./catalog.js";
import { loadConfig } from "./config.js";
import { GeminiVisionClient } from "./gemini.js";
import { createLogger } from "./logger.js";
import { RecognitionService } from "./recognition.js";

async function main(): Promise<void> {
  const config = loadConfig();
  const logger = createLogger(config.logLevel);

  const catalog = await loadCatalog(config.catalogPath);
  for (const warning of catalog.warnings) logger.warn(warning);
  logger.info("character catalog loaded", {
    path: config.catalogPath,
    characters: catalog.characters.length,
    ids: catalog.characters.map((c) => c.id),
  });

  if (catalog.isEmpty) {
    logger.warn("catalog is empty: recognition will answer 422 until licensed characters are added");
  }
  if (config.geminiApiKey === null) {
    logger.warn("GEMINI_API_KEY is not set: recognition will answer 502 until backend/.env is filled in");
  }

  const vision = new GeminiVisionClient(config, logger);
  const service = new RecognitionService(vision, catalog, config, logger);
  const app = createApp({ config, catalog, service, logger });

  const server = app.listen(config.port, "0.0.0.0", () => {
    logger.info("backend listening", {
      port: config.port,
      model: config.geminiModel,
      recognitionConfigured: config.geminiApiKey !== null && !catalog.isEmpty,
    });
  });

  const shutdown = (signal: string): void => {
    logger.info("shutting down", { signal });
    server.close(() => process.exit(0));
    setTimeout(() => process.exit(1), 5000).unref();
  };
  process.on("SIGINT", () => shutdown("SIGINT"));
  process.on("SIGTERM", () => shutdown("SIGTERM"));
}

main().catch((error: unknown) => {
  const message = error instanceof Error ? error.message : String(error);
  // Startup problems are configuration problems; say so plainly and exit non-zero.
  console.error(JSON.stringify({ level: "error", message: "backend failed to start", reason: message }));
  process.exit(1);
});
