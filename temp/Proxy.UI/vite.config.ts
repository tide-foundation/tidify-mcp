import { readFileSync } from 'node:fs'
import react from '@vitejs/plugin-react'
import { defineConfig, type Connect, type Plugin } from 'vite'

// The ASP.NET server (Proxy.Server) this dev server forwards API calls to
const target = process.env.ASPNETCORE_URLS?.split(';')[0] ?? 'http://localhost:5280'

// During login TideCloak loads /tide_dpop/iss/{hex}/aud/{hex}/tide_dpop_auth.html from this app to confirm the browser
// holds the DPoP key. Every such path gets the same page (public/tide_dpop_auth.html, copied unchanged from
// @tidecloak/js) with these headers. Proxy.Server does the same in production.
const dpopPageHeaders = {
  'Content-Type': 'text/html; charset=utf-8',
  'Content-Security-Policy': "default-src 'self'; script-src 'self' 'sha256-utc6UrebuHOyLd/2aiMXS/p1EDy9UZBDe/XEMKDw9Mc='; style-src 'self' 'sha256-F7OJTdJYct4J+cQfuJUoDauitndqt8pAc8EbA8gwDPU='",
  'Allow-CSP-From': '*',
}

function tideDpopPage(): Plugin {
  const serve: Connect.NextHandleFunction = (req, res, next) => {
    if (!req.url?.startsWith('/tide_dpop/')) return next()
    res.writeHead(200, dpopPageHeaders)
    res.end(readFileSync(new URL('./public/tide_dpop_auth.html', import.meta.url)))
  }
  return {
    name: 'tide-dpop-page',
    configureServer: server => { server.middlewares.use(serve) },
    configurePreviewServer: server => { server.middlewares.use(serve) },
  }
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tideDpopPage()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '^/api': { target, secure: false },
    },
  },
})
