# Proxy.UI

The React frontend for Proxy.Server, built with Vite and TypeScript.

## Running it

Run Proxy.Server (`dotnet run` in `../Proxy.Server`). It starts this project's Vite dev server for you. To run only the UI, use `npm run dev` here.

## Folder layout

```
src/
  main.tsx              Starts React
  App.tsx               The header and the routes (which page shows for which URL)
  api/                  Calls to Proxy.Server, one file per controller
    client.ts           The shared fetch wrapper
    mcps.ts
  components/           Reusable building blocks that know nothing about MCPs, admin, etc.
    Dialog.tsx          With Dialog.module.css next to it: styles only it uses
    Field.tsx
    ...
  styles/               Global styles (see Styling)
  features/             One folder per area of the app
    mcps/
      McpsPage.tsx      The page at /mcps
      mcp.ts            MCP types
      ConfigureAccessDialog.tsx
      AddMcpDialog/     A component big enough to be split into several files
        AddMcpDialog.tsx
        ...
    admin/
      AdminPage.tsx     The page at /admin
```

Where does a new file go?

- Is it only used by one area, such as MCPs? Put it in that area's `features/` folder.
- Could any area use it, such as a button style or a picker? Put it in `components/`.
- Does it call Proxy.Server? Put the call in `api/`, in the file for that controller.
- When a component outgrows one file, give it a folder with the same name and keep the main file's name the same.

## Naming

- **Components** (files that render UI) use PascalCase, and the file is named after the component it exports: `AddMcpDialog.tsx` exports `AddMcpDialog`.
- **Other code** (types, helpers) uses camelCase: `mcp.ts`, `draft.ts`.
- **Pages** end in `Page`: `McpsPage`.
- **Dialogs** end in `Dialog`: `AddMcpDialog`. A dialog is a box that pops up over the page. Ours are all *modal*, meaning they block the page until closed. Every one of them is built on `components/Dialog.tsx`, with its content in `DialogBody` and its buttons in `DialogFooter`.
- **Steps** of a multi-step dialog end in `Step`: `ServerStep`.

## Styling

The app follows the Tide style guide (`~/tide-style-guide/tide-style-guide.md`). Its worked example, `~/mcp-manager`, shows these screens styled.

**Where styles go:**

| File | What goes in it |
|---|---|
| `styles/tokens.css` | The guide's design tokens (section 11), copied as is. The only place raw colours and sizes appear. Update it from the guide, never by hand. |
| `styles/base.css` | Defaults for plain HTML elements: body, headings, inputs, tables, focus rings. No classes. |
| `styles/components.css` | Classes more than one component uses: `.page`, `.page-head`, `.btn`, `.btn-primary`, `.btn-secondary`, `.btn-danger`, `.btn-icon`, `.hint`, `.error`, `.mono`, `.status`, `.pill`, `.option`, `.table-wrap`, `.skeleton`. |
| `Something.module.css` next to `Something.tsx` | Styles only that component uses. Vite scopes the class names to the component, so they can't clash. |

**Rules:**

- Use a token (`var(--tide-space-4)`), never a raw value. Prefer the semantic tokens (`--tide-brand`, `--tide-border`) over the palette (`--tide-teal-800`).
- A style used by one component goes in its module. Move it to `components.css` once a second component needs it.
- Buttons are `btn` plus one variant: `<button className="btn btn-primary">`. One primary button per view.
- Icons come from `lucide-react`, 16px in buttons, always next to a word or with an `aria-label`.
- Form fields use `Field` (label, hint and error wired up for screen readers). Secrets use `SecretInput`. Callouts use `Callout`.
