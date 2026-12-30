# Intelligent Document Q&A Web

Angular 22 standalone frontend for the local document Q&A application. Angular runs zoneless and uses signals for reactive UI state.

## Screens and services

- src/app/auth - login and registration screens.
- src/app/dashboard - dashboard, chat board, and document library components.
- src/app/core - typed HTTP API clients, bearer-token interceptor, auth guard, and API models.
- src/environments/environment.ts - base URLs of the backend services.

Component TypeScript handles screen state and user actions. API services handle HTTP requests.

## Run

From this directory:

    npm ci
    npm start

Start the backend services from the solution, then open the address that `npm start` prints.

Create an optimized build with:

    npm run build
