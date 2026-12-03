import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// In development the React app runs on :5173 and forwards /api calls to the .NET API,
// so the browser never needs CORS. In production the built files are served by the API itself.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: 'http://localhost:5252', changeOrigin: true },
      '/health': { target: 'http://localhost:5252', changeOrigin: true },
    },
  },
})
