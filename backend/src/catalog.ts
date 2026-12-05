import { readFile } from "node:fs/promises";

export interface CharacterEntry {
  readonly id: string;
  readonly displayName: string;
}

export interface Catalog {
  readonly characters: ReadonlyArray<CharacterEntry>;
  readonly version: number;
  readonly warnings: ReadonlyArray<string>;
}

export interface CatalogState extends Catalog {
  get(id: string): CharacterEntry | undefined;
  /** Look up by display name as well as id, for labels a model returns instead of an id. */
  findByName(name: string): CharacterEntry | undefined;
  readonly isEmpty: boolean;
}

const SAFE_ID = /^[A-Za-z0-9_-]+$/;

function normalise(value: string): string {
  return value.trim().toLowerCase();
}

export function createCatalog(characters: CharacterEntry[], version: number, warnings: string[] = []): CatalogState {
  const byId = new Map<string, CharacterEntry>();
  const byName = new Map<string, CharacterEntry>();
  for (const character of characters) {
    byId.set(normalise(character.id), character);
    byName.set(normalise(character.displayName), character);
  }
  return {
    characters,
    version,
    warnings,
    isEmpty: characters.length === 0,
    get(id: string) {
      return byId.get(normalise(id));
    },
    findByName(name: string) {
      const direct = byName.get(normalise(name)) ?? byId.get(normalise(name));
      if (direct) return direct;
      const slug = normalise(name).replace(/[\s_]+/g, "-");
      return byId.get(slug) ?? byName.get(slug);
    },
  };
}

/**
 * The backend reads the same catalog.json that ships inside the app, so a
 * character id can never be returned that the app cannot display. A missing or
 * empty catalog is a valid, reported state rather than a crash.
 */
export async function loadCatalog(file: string): Promise<CatalogState> {
  let text: string;
  try {
    text = await readFile(file, "utf8");
  } catch (error) {
    const code = (error as NodeJS.ErrnoException).code;
    if (code === "ENOENT") {
      return createCatalog([], 0, [`Character catalog not found at ${file}; recognition will report no installed characters.`]);
    }
    throw error;
  }

  let document: unknown;
  try {
    document = JSON.parse(text);
  } catch (error) {
    return createCatalog([], 0, [`Character catalog at ${file} is not valid JSON: ${(error as Error).message}`]);
  }

  if (typeof document !== "object" || document === null) {
    return createCatalog([], 0, [`Character catalog at ${file} is not a JSON object.`]);
  }

  const version = typeof (document as { version?: unknown }).version === "number" ? (document as { version: number }).version : 0;
  const rawCharacters = (document as { characters?: unknown }).characters;
  if (!Array.isArray(rawCharacters)) {
    return createCatalog([], version, [`Character catalog has no "characters" array.`]);
  }

  const warnings: string[] = [];
  const accepted: CharacterEntry[] = [];
  const seen = new Set<string>();

  rawCharacters.forEach((raw, index) => {
    if (typeof raw !== "object" || raw === null) {
      warnings.push(`Character entry ${index} is not an object; ignored.`);
      return;
    }
    const entry = raw as Record<string, unknown>;
    const id = typeof entry.id === "string" ? entry.id.trim() : "";
    if (id === "" || !SAFE_ID.test(id)) {
      warnings.push(`Character entry ${index} has a missing or unsafe id; ignored.`);
      return;
    }
    if (seen.has(normalise(id))) {
      warnings.push(`Duplicate character id "${id}" ignored.`);
      return;
    }
    if (typeof entry.license !== "string" || entry.license.trim() === "") {
      warnings.push(`Character "${id}" has no licence; ignored (docs/ASSET_POLICY.md).`);
      return;
    }
    seen.add(normalise(id));
    const displayName = typeof entry.displayName === "string" && entry.displayName.trim() !== "" ? entry.displayName.trim() : id;
    accepted.push({ id, displayName });
  });

  return createCatalog(accepted, version, warnings);
}
