// 'oauth': signed in through the MCP server's OAuth flow. 'none': open access, or an API key in a request header.
export type McpAuthentication = 'oauth' | 'none'

export type Mcp = {
  id: number
  name: string
  type: string
  url: string
  authentication: McpAuthentication
  // False for an OAuth MCP that still needs signing in
  authenticated: boolean
  // Roles a user needs to access this MCP
  requiredRoles: string[]
  // ISO date, UTC
  updatedAt: string
}

export type McpHeader = {
  name: string
  value: string
}

export type NewMcp = {
  name: string
  url: string
  authentication: McpAuthentication
  // Pre-registered OAuth client, for authorization servers that need one
  oauthClientId?: string
  oauthClientSecret?: string
  // Sent with every request whichever authentication is picked, e.g. an API key
  headers: McpHeader[]
}
