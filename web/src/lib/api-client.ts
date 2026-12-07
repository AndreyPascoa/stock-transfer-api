export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

type Method = "GET" | "POST" | "PUT";

export async function request<T>(
  path: string,
  options: { method?: Method; signal?: AbortSignal; body?: unknown } = {},
): Promise<T> {
  const method = options.method ?? (options.body ? "POST" : "GET");
  const headers: Record<string, string> = { Accept: "application/json" };
  if (options.body) headers["Content-Type"] = "application/json";
  let response: Response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      headers,
      body: options.body ? JSON.stringify(options.body) : undefined,
      cache: "no-store",
      signal: options.signal,
    });
  } catch (error) {
    if (options.signal?.aborted) throw error;
    throw new ApiError(
      0,
      "Não foi possível conectar. Confira sua conexão e tente novamente.",
    );
  }
  const data: unknown = await response.json().catch(() => null);
  if (!response.ok) throw new ApiError(response.status, errorMessage(data));
  if (data === null)
    throw new ApiError(
      502,
      "O serviço retornou uma resposta inválida. Tente novamente.",
    );
  return data as T;
}

// The API answers with Problem Details. Validation errors list each field.
function errorMessage(data: unknown) {
  if (data && typeof data === "object") {
    if ("detail" in data && typeof data.detail === "string") return data.detail;
    if ("errors" in data && data.errors && typeof data.errors === "object") {
      const first = Object.values(data.errors as Record<string, string[]>)[0];
      if (first?.[0]) return first[0];
    }
  }
  return "Não foi possível concluir a solicitação. Confira os dados e tente novamente.";
}
