# Proxy.UI

The React frontend for Proxy.Server, built with Vite and TypeScript.

## Running it

Run Proxy.Server (`dotnet run` in `../Proxy.Server`). It starts this project's Vite dev server for you. To run only the UI, use `npm run dev` here.

## Folder layout

```
src/
  main.tsx              Starts React
  App.tsx               The header and the routes (which page shows for which URL)
  components/           Reusable building blocks that know nothing about MCPs, admin, etc.
    Dialog.tsx
    RoleSelect.tsx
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
- When a component outgrows one file, give it a folder with the same name and keep the main file's name the same.

## Naming

- **Components** (files that render UI) use PascalCase, and the file is named after the component it exports: `AddMcpDialog.tsx` exports `AddMcpDialog`.
- **Other code** (types, helpers) uses camelCase: `mcp.ts`, `draft.ts`.
- **Pages** end in `Page`: `McpsPage`.
- **Dialogs** end in `Dialog`: `AddMcpDialog`. A dialog is a box that pops up over the page. Ours are all *modal*, meaning they block the page until closed. Every one of them is built on `components/Dialog.tsx`.
- **Steps** of a multi-step dialog end in `Step`: `ServerStep`.

## Styling

There is no CSS yet, on purpose. Layout uses plain HTML elements only.
