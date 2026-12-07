import type { NextRequest } from "next/server";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";
type Context = { params: Promise<{ path: string[] }> };

// Only the routes the screens use reach the API.
const allowed: Record<string, RegExp> = {
  GET: /^(stores|products|transfers|replenishment\/suggestions|stores\/[1-9]\d*\/stock|products\/[1-9]\d*\/stock|transfers\/[1-9]\d*)$/,
  POST: /^(transfers|transfers\/[1-9]\d*\/(approve|ship|receive|reject|cancel))$/,
  PUT: /^stores\/[1-9]\d*\/stock\/[1-9]\d*$/,
};

async function forward(request: NextRequest, context: Context) {
  const { path } = await context.params;
  const endpoint = path.join("/");
  if (!allowed[request.method]?.test(endpoint))
    return Response.json({ detail: "Rota não encontrada." }, { status: 404 });

  const hasBody = request.method !== "GET";
  const headers = new Headers({ Accept: "application/json" });
  if (hasBody) headers.set("Content-Type", "application/json");
  try {
    // Resolve at request time, allowing one image in local and Docker environments.
    const target = new URL(
      `/api/${endpoint}${request.nextUrl.search}`,
      process.env.API_BASE_URL ?? "http://127.0.0.1:5080",
    );
    const response = await fetch(target, {
      method: request.method,
      headers,
      body: hasBody ? (await request.text()) || undefined : undefined,
      cache: "no-store",
      redirect: "error",
      signal: AbortSignal.timeout(15000),
    });
    return new Response(await response.text(), {
      status: response.status,
      headers: {
        "Content-Type": "application/json; charset=utf-8",
        "Cache-Control": "no-store, private",
      },
    });
  } catch {
    return Response.json(
      { detail: "O serviço está indisponível. Tente novamente em instantes." },
      { status: 503, headers: { "Cache-Control": "no-store" } },
    );
  }
}

export const GET = forward;
export const POST = forward;
export const PUT = forward;
