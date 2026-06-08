# TimeClock — Frontend

The React dashboard for the TimeClock attendance system. Built with **Vite + React + TypeScript + Tailwind CSS + shadcn/ui**.

## Quick start

```bash
npm install
npm run dev      # http://localhost:5173
```

The backend must be running (see the [root README](../README.md)). By default the client calls `http://localhost:5064`; override it by copying `.env.example` to `.env` and setting `VITE_API_BASE_URL`.

## Scripts

| Script | Description |
|---|---|
| `npm run dev` | Start the Vite dev server (port 5173, strict). |
| `npm run build` | Type-check (`tsc`) and produce a production build in `dist/`. |
| `npm run preview` | Preview the production build locally. |
| `npm run lint` | Type-check only (`tsc --noEmit`). |

## What's inside

- **`auth/AuthContext.tsx`** — JWT state, `localStorage` persistence, expiry check, and auto-logout on any `401`.
- **`lib/api.ts`** — a small typed `fetch` wrapper that attaches the bearer token, parses RFC 7807 `ProblemDetails` into friendly messages, and distinguishes network failures from business errors.
- **`components/ui/`** — hand-authored shadcn/ui-style primitives (button, card, input, label, table, badge) on Tailwind design tokens, so there's no opaque component dependency.
- **`pages/`** — `Login`, `Dashboard` (live shift timer + clock control), `History` (filterable table), `Summary` (per-day hours with cross-midnight splitting).

## Notes

- Timestamps from the API are UTC ISO strings; the UI renders them in the browser's local timezone while the backend stays the UTC source of truth.
- Each timestamp shows a **Verified** (external time service) or **Fallback** (server clock) badge, mirroring the backend's `TimeSource`.
- The app defaults to a dark theme (`<html class="dark">`); the light palette is defined in `src/index.css` and switches via the `dark` class.
