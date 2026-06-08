import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import path from "path";

// API calls go directly to the backend (CORS is enabled there for this origin).
// Override the target with VITE_API_BASE_URL if your backend runs elsewhere.
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
    },
  },
  server: {
    port: 5173,
    strictPort: true,
  },
});
