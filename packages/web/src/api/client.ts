import createClient, { type Middleware } from 'openapi-fetch';
import { type paths } from './schema';

export class ApiRequestError extends Error {
  constructor(
    public status: number,
    public body?: string,
  ) {
    super(`HTTP ${status}`);
  }
}

const errorMiddleware: Middleware = {
  async onResponse({ response }) {
    if (!response.ok) {
      const body = await response
        .clone()
        .text()
        .catch(() => undefined);
      throw new ApiRequestError(response.status, body);
    }
  },
};

// Same-origin (dev: Vite proxy → :5204); the httpOnly session cookie rides every request.
export const client = createClient<paths>({ baseUrl: '/', credentials: 'include' });
client.use(errorMiddleware);
