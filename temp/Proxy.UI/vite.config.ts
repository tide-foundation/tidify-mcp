import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The ASP.NET server (Proxy.Server) this dev server forwards API calls to
const target = process.env.ASPNETCORE_URLS?.split(';')[0] ?? 'http://localhost:5280'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '^/api': { target, secure: false },
    },
  },
})
