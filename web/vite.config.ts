import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // The browser talks to one address. Vite passes /api calls on to the C# app.
    proxy: { '/api': 'http://localhost:5080' },
  },
})
