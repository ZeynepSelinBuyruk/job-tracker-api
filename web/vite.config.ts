import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react()],
  // The API serves the built app from its wwwroot folder.
  build: { outDir: '../src/JobTracker.Api/wwwroot', emptyOutDir: true },
  server: {
    // The browser sees one origin in development too, so the API needs no CORS setup.
    proxy: { '/api': 'http://localhost:8080' },
  },
  test: { environment: 'jsdom', restoreMocks: true, unstubGlobals: true },
})
