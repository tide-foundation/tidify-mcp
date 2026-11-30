import type { Mcp, NewMcp } from '../features/mcps/mcp.ts'
import { request } from './client.ts'

// Calls to Proxy.Server's McpsController.

export function listMcps(): Promise<Mcp[]> {
  return request('/api/mcps')
}

export function addMcp(mcp: NewMcp): Promise<Mcp> {
  return request('/api/mcps', {
    method: 'POST',
    body: JSON.stringify({
      name: mcp.name,
      type: 'http',
      url: mcp.url,
      authentication: mcp.authentication,
      oauthClientId: mcp.oauthClientId,
      oauthClientSecret: mcp.oauthClientSecret,
      headers: mcp.headers.map((header) => ({ key: header.name, value: header.value })),
    }),
  })
}

// Not fetched: the browser navigates here, goes through the authorization server's sign-in, and comes back to /mcps
// (with ?authError=<message> if it failed)
export function authorizeUrl(id: number): string {
  return `/api/mcps/${id}/authorize`
}

export function setRequiredRoles(id: number, requiredRoles: string[]): Promise<Mcp> {
  return request(`/api/mcps/${id}/required-roles`, { method: 'PUT', body: JSON.stringify(requiredRoles) })
}
