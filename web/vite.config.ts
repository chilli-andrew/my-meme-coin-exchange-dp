import { reactRouter } from "@react-router/dev/vite";
import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

// Where Kestrel listens. `dotnet run` passes its own URLs down when SpaProxy starts Vite.
const api = process.env.ASPNETCORE_URLS?.split(";")[0] ?? "http://localhost:5180";

export default defineConfig({
  plugins: [tailwindcss(), reactRouter()],
  resolve: {
    tsconfigPaths: true,
  },
  server: {
    // SpaProxy waits for exactly this port, so never drift to another one.
    port: 5173,
    strictPort: true,
    // Same-origin in development: the browser calls /api on Vite, which forwards to the API.
    proxy: { "/api": api },
  },
});
