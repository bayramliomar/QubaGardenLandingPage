import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "path";
import type { Plugin } from "vite";
import type { IncomingMessage, ServerResponse } from "node:http";
// Shared with the deployed serverless function; typed by api/*.d.ts
import { isKnownUnit } from "../../api/_feeds.js";
import { getUnitCalendar } from "../../api/_calendar.js";

const rawPort = process.env.PORT ?? "5173";

const port = Number(rawPort);

if (Number.isNaN(port) || port <= 0) {
  throw new Error(`Invalid PORT value: "${rawPort}"`);
}

const basePath = process.env.BASE_PATH ?? "/";

/**
 * Mirrors the deployed `/api/availability/{unit}` function in dev and preview,
 * reusing the same modules so the two cannot drift apart (ROADMAP O-1).
 */
function availabilityProxyPlugin(mode: string): Plugin {
  const route = /\/api\/availability\/([a-z0-9]+)\/?$/;

  // Feed URLs live in the repo-root `.env` locally and in the hosting
  // provider's environment in production; a real variable wins over the file.
  const repoRoot = path.resolve(import.meta.dirname, "../..");
  const env = { ...loadEnv(mode, repoRoot, ""), ...process.env };

  const middleware = async (req: IncomingMessage, res: ServerResponse, next: () => void) => {
    const url = req.url ? new URL(req.url, "http://localhost") : null;
    const unit = url?.pathname.match(route)?.[1];

    if (!unit) {
      next();
      return;
    }

    const send = (status: number, body: string, contentType: string) => {
      res.statusCode = status;
      res.setHeader("Content-Type", contentType);
      res.end(body);
    };

    if (req.method !== "GET") {
      res.setHeader("Allow", "GET");
      send(405, "Method not allowed", "text/plain; charset=utf-8");
      return;
    }

    if (!isKnownUnit(unit)) {
      send(404, "Unknown unit", "text/plain; charset=utf-8");
      return;
    }

    try {
      const result = await getUnitCalendar(unit, env);
      if (!result.ok) {
        send(result.status, result.error, "text/plain; charset=utf-8");
        return;
      }
      res.setHeader("Cache-Control", "no-store");
      send(200, result.calendar, "text/calendar; charset=utf-8");
    } catch (error) {
      send(502, error instanceof Error ? error.message : "Failed to build calendar", "text/plain; charset=utf-8");
    }
  };

  return {
    name: "availability-proxy",
    configureServer(server) {
      server.middlewares.use(middleware);
    },
    configurePreviewServer(server) {
      server.middlewares.use(middleware);
    },
  };
}

/** Local copy of the site API (apps/api, QubaGarden.Api). Without it the site shows its defaults. */
const siteApiProxy = {
  "/api/site": { target: "http://localhost:5127", rewrite: () => "/v1/site" },
  "/api/closed-days": { target: "http://localhost:5127", rewrite: () => "/v1/availability" },
  "/api/visit": { target: "http://localhost:5127", rewrite: () => "/v1/visits" },
  "/api/chat": { target: "http://localhost:5127", rewrite: () => "/v1/chat" },
  "/api/bookings": { target: "http://localhost:5127", rewrite: (path: string) => path.replace("/api/", "/v1/") },
  "/api/offer": { target: "http://localhost:5127", rewrite: () => "/v1/offer" },
};

export default defineConfig(({ mode }) => ({
  base: basePath,
  plugins: [
    react(),
    tailwindcss(),
    availabilityProxyPlugin(mode),
  ],
  resolve: {
    alias: {
      "@": path.resolve(import.meta.dirname, "src"),
    },
    dedupe: ["react", "react-dom"],
  },
  root: path.resolve(import.meta.dirname),
  build: {
    outDir: path.resolve(import.meta.dirname, "dist/public"),
    emptyOutDir: true,
  },
  server: {
    port,
    strictPort: true,
    proxy: siteApiProxy,
    fs: {
      strict: true,
    },
  },
  preview: {
    port,
    proxy: siteApiProxy,
  },
}));
