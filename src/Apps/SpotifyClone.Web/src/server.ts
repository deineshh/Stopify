import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
/** The reverse proxy in front says how the browser asked for the page (see deploy/Caddyfile). */
const angularApp = new AngularNodeAppEngine({
  trustProxyHeaders: ['x-forwarded-for', 'x-forwarded-host', 'x-forwarded-proto'],
});

/** The build puts a hash of the content into these names, so they never change. */
const HASHED_FILE = /-[A-Z0-9]{8}\.(js|css)$/;

/**
 * The API (/api, /hubs) and the media storage (/audio, /images) are separate services: in production a
 * reverse proxy routes those paths to them. If one reaches this server anyway, answer 404 instead of
 * rendering the app's HTML, so a missing proxy rule fails loudly rather than as "invalid JSON".
 */
app.use(['/api', '/hubs', '/audio', '/images'], (req, res) => {
  res
    .status(404)
    .type('application/problem+json')
    .send(
      JSON.stringify({
        title: 'NotFound',
        status: 404,
        detail: `${req.originalUrl} is served by the Stopify API or storage, not the web app. Route it there in the reverse proxy.`,
      }),
    );
});

/**
 * Serve static files from /browser. Browsers ask about the other ones every time (it's a 304 if
 * they haven't changed): an old service worker or stylesheet would keep an old version alive.
 */
app.use(
  express.static(browserDistFolder, {
    index: false,
    redirect: false,
    setHeaders: (res, path) =>
      res.setHeader('Cache-Control', HASHED_FILE.test(path) ? 'public, max-age=31536000, immutable' : 'no-cache'),
  }),
);

/**
 * Handle all other requests by rendering the Angular application.
 */
app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) =>
      response ? writeResponseToNodeResponse(response, res) : next(),
    )
    .catch(next);
});

/**
 * Start the server if this module is the main entry point, or it is ran via PM2.
 * The server listens on the port defined by the `PORT` environment variable, or defaults to 4000.
 */
if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }

    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/**
 * Request handler used by the Angular CLI (for dev-server and during build) or Firebase Cloud Functions.
 */
export const reqHandler = createNodeRequestHandler(app);
