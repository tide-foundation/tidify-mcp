import type { McpAuthentication, McpHeader, NewMcp } from '../mcp.ts'

export const maxHeaders = 4

// A header row being edited: the id keeps each row's inputs stable when another row is removed
export type HeaderRow = McpHeader & { id: string }

// Everything the dialog collects, kept across steps so Back loses nothing
export type McpDraft = {
  name: string
  url: string
  authentication: McpAuthentication
  headers: HeaderRow[]
}

export type DraftChange = (change: Partial<McpDraft>) => void

export const emptyDraft: McpDraft = { name: '', url: '', authentication: 'sign-in', headers: [] }

export function newHeaderRow(): HeaderRow {
  return { id: crypto.randomUUID(), name: '', value: '' }
}

export function toNewMcp(draft: McpDraft): NewMcp {
  return {
    name: draft.name.trim(),
    url: draft.url.trim(),
    authentication: draft.authentication,
    headers: draft.headers
      .filter((header) => header.name.trim())
      .map((header) => ({ name: header.name.trim(), value: header.value })),
  }
}
