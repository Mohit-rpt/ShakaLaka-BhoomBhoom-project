import { Router } from "express";
import type { NextFunction, Request, Response } from "express";
import multer from "multer";
import type { AppConfig } from "../config.js";
import { validateImage } from "../imageValidation.js";
import type { RecognitionService } from "../recognition.js";

export function createRecognizeRouter(config: AppConfig, service: RecognitionService): Router {
  const router = Router();

  // Memory storage: the drawing is validated, forwarded and then dropped. Nothing is written to disk.
  const upload = multer({
    storage: multer.memoryStorage(),
    limits: { fileSize: config.maxImageBytes, files: 1, fields: 4 },
  });

  router.post("/recognize", upload.single("image"), (req: Request, res: Response, next: NextFunction) => {
    const requestId = res.locals.requestId as string;

    const localeValue = (req.body as Record<string, unknown> | undefined)?.locale;
    const locale = typeof localeValue === "string" && localeValue.trim() !== "" ? localeValue.trim() : undefined;

    Promise.resolve()
      .then(async () => {
        const image = validateImage(req.file, config.maxImageBytes);
        const result = await service.recognise({
          image: image.buffer,
          mimeType: image.mimeType,
          locale,
          requestId,
        });
        res.status(200).json(result);
      })
      .catch(next);
  });

  return router;
}
