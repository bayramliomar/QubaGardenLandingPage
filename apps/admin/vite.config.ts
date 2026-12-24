import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// The .NET admin host serves `dist`; in dev it only answers the API calls.
const adminHost = "http://localhost:5200";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: { port: 5174, strictPort: true, proxy: { "/api": adminHost, "/media": adminHost } },
});
