import { randomUUID } from "node:crypto";
import express from "express";
import type { Express, NextFunction, Request, Response } from "express";
import { rateLimit } from "express-rate-limit";
import multer from "multer";
import type { CatalogState } from "./catalog.js";
import type { AppConfig } from "./config.js";
import { ApiError } from "./errors.js";
import type { Logger } from "./logger.js";
import type { RecognitionService } from "./recognition.js";
import { createRecognizeRouter } from "./routes/recognize.js";

export interface AppDependencies {
  config: AppConfig;
  catalog: CatalogState;
  service: RecognitionService;
  logger: Logger;
}

export function createApp({ config, catalog, service, logger }: AppDependencies): Express {
  const app = express();
  app.disable("x-powered-by");
  app.set("trust proxy", 1);

  app.use((req: Request, res: Response, next: NextFunction) => {
    const incoming = req.header("x-request-id");
    const requestId = incoming && /^[A-Za-z0-9_-]{8,64}$/.test(incoming) ? incoming : randomUUID();
    res.locals.requestId = requestId;
    res.setHeader("X-Request-Id", requestId);
    const started = Date.now();
    res.on("finish", () => {
      logger.info("request", {
        requestId,
        method: req.method,
        path: req.path,
        status: res.statusCode,
        durationMs: Date.now() - started,
      });
    });
    next();
  });

  app.get("/health", (_req: Request, res: Response) => {
    res.status(200).json({
      status: "ok",
      version: config.version,
      characters: catalog.characters.length,
      recognitionConfigured: config.geminiApiKey !== null && !catalog.isEmpty,
      model: config.geminiModel,
    });
  });

  const limiter = rateLimit({
    windowMs: config.rateLimitWindowMs,
    limit: config.rateLimitMax,
    standardHeaders: "draft-7",
    legacyHeaders: false,
    handler: (req: Request, res: Response) => {
      const requestId = res.locals.requestId as string;
      logger.warn("rate limited", { requestId, ip: req.ip });
      res.status(429).json({
        code: "rate_limited",
        message: "Too many drawings at once. Please wait a moment and try again.",
        requestId,
      });
    },
  });

  app.use("/api/v1", limiter, createRecognizeRouter(config, service));

  app.use((req: Request, res: Response) => {
    res.status(404).json({
      code: "not_found",
      message: `No route for ${req.method} ${req.path}.`,
      requestId: res.locals.requestId as string,
    });
  });

  app.use((error: unknown, _req: Request, res: Response, next: NextFunction) => {
    if (res.headersSent) {
      next(error);
      return;
    }

    const requestId = res.locals.requestId as string;

    if (error instanceof ApiError) {
      if (error.status >= 500) {
        logger.error("request failed", { requestId, code: error.code, status: error.status });
      }
      res.status(error.status).json({ code: error.code, message: error.publicMessage, requestId });
      return;
    }

    if (error instanceof multer.MulterError) {
      const tooLarge = error.code === "LIMIT_FILE_SIZE";
      logger.warn("upload rejected", { requestId, code: error.code });
      res.status(400).json({
        code: "invalid_image",
        message: tooLarge
          ? `That drawing is too large. Keep it under ${Math.round(config.maxImageBytes / (1024 * 1024))} MB.`
          : "The drawing upload was not understood. Please try again.",
        requestId,
      });
      return;
    }

    logger.error("unhandled request error", {
      requestId,
      reason: error instanceof Error ? error.message : String(error),
    });
    res.status(500).json({
      code: "internal_error",
      message: "Something went wrong on the drawing server.",
      requestId,
    });
  });

  return app;
}
