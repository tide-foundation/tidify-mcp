import { request } from './client.ts'

// Calls to Proxy.Server's OAuthController.

export type OAuthClient = {
  // Where the authorization server sends the browser back to after sign-in
  redirectUri: string
}

export function getOAuthClient(): Promise<OAuthClient> {
  return request('/api/oauth/client')
}
