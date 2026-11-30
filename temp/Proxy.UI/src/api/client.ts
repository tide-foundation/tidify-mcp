// Shared fetch wrapper for calls to Proxy.Server. In development Vite forwards /api to the server.

export async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    ...init,
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
  })
  if (!response.ok) throw new Error(await errorMessage(response))
  return response.json()
}

// ASP.NET sends validation failures as { title, errors: { field: [messages] } }
async function errorMessage(response: Response): Promise<string> {
  try {
    const problem = await response.json()
    const details = Object.values<string[]>(problem.errors ?? {}).flat()
    return details.length ? details.join(' ') : (problem.title ?? response.statusText)
  } catch {
    return `${response.status} ${response.statusText}`
  }
}
