# Intelligent Document Q&A Web

Angular 22 standalone frontend for the local document Q&A application. Angular runs zoneless and uses signals for reactive UI state.

## Screens and services

- src/app/auth - login and registration screens.
- src/app/dashboard - dashboard, chat board, and document library components.
- src/app/core - typed HTTP API clients, bearer-token interceptor, auth guard, and API models.
- src/environments/environment.ts - Documents API base URL (http://localhost:5081/api) and Authentication service base URL (http://localhost:5084/api).

Component TypeScript handles screen state and user actions. API services handle HTTP requests.

## Run

From this directory:

    npm ci
    npm start

Open http://localhost:4200. Start the backend services from the solution. Authentication must run on port 5084 and the Documents API on port 5081.

Create an optimized build with:

    npm run build
