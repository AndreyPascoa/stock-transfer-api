import { createServer } from "node:http";

// Transport fixture: only launched by Playwright, never imported by the app.
// It echoes what the proxy forwarded, so proxy.spec can check path, query and body.
createServer(async (request, response) => {
  const chunks = [];
  for await (const chunk of request) chunks.push(chunk);
  response.setHeader("Content-Type", "application/json");
  if (request.url === "/health") return response.end('{"status":"ok"}');
  if (request.url.startsWith("/api/transfers/409/")) {
    response.statusCode = 409;
    return response.end(
      JSON.stringify({ detail: "Cannot ship a transfer that is Requested." }),
    );
  }
  response.statusCode = 200;
  response.end(
    JSON.stringify({
      path: request.url,
      method: request.method,
      body: chunks.length ? JSON.parse(Buffer.concat(chunks).toString()) : null,
    }),
  );
}).listen(3321, "127.0.0.1");
