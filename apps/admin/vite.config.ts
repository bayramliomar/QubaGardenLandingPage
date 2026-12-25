import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { fileURLToPath } from "node:url";
import { defineConfig } from "vite";

// The .NET admin host serves `dist`; in dev it only answers the API calls.
const adminHost = "http://localhost:5200";

export default defineConfig({
  // The 3D house is the site's own; it names its files with "@/".
  resolve: { alias: { "@": fileURLToPath(new URL("../web/src", import.meta.url)) }, dedupe: ["react", "react-dom", "lucide-react"] },
  plugins: [react(), tailwindcss()],
  server: { port: 5174, strictPort: true, proxy: { "/api": adminHost, "/media": adminHost } },
});
