export declare const knownUnits: string[];

export declare function isKnownUnit(value: unknown): value is "floor1" | "floor2" | "whole";

export declare function resolveUnitFeeds(
  unit: string,
  env?: NodeJS.ProcessEnv,
): { feeds: { key: string; url: URL }[]; missing: string[] };
