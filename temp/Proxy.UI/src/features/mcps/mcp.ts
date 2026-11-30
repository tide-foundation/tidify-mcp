export type Mcp = {
  id: number
  name: string
  type: string
  url: string
  authenticated: boolean
  // Roles a user needs to access this MCP
  requiredRoles: string[]
  // ISO date, UTC
  updatedAt: string
}

export type McpAuthentication = 'sign-in' | 'none'

export type McpHeader = {
  name: string
  value: string
}

export type NewMcp = {
  name: string
  url: string
  // Not sent to Proxy.Server yet: the database has nowhere to store it
  authentication: McpAuthentication
  // Sent with every request whichever authentication is picked, e.g. an API key
  headers: McpHeader[]
}
