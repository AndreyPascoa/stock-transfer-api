import { expect, test } from "@playwright/test";

// No page.route here: these requests go through the real Next.js proxy to the fixture server.

test("encaminha rotas permitidas com a query e o corpo", async ({ request }) => {
  const list = await request.get("/api/transfers?status=Requested");
  expect(list.status()).toBe(200);
  expect(await list.json()).toMatchObject({
    path: "/api/transfers?status=Requested",
    method: "GET",
  });

  const reject = await request.post("/api/transfers/7/reject", { data: { reason: "Sem estoque" } });
  expect(await reject.json()).toMatchObject({
    path: "/api/transfers/7/reject",
    method: "POST",
    body: { reason: "Sem estoque" },
  });

  const adjust = await request.put("/api/stores/2/stock/1", {
    data: { quantity: 10, minimumQuantity: 5 },
  });
  expect(await adjust.json()).toMatchObject({ method: "PUT", path: "/api/stores/2/stock/1" });
});

test("bloqueia rotas e métodos que as telas não usam", async ({ request }) => {
  expect((await request.post("/api/stores", { data: {} })).status()).toBe(404);
  expect((await request.delete("/api/transfers/1")).status()).toBe(405);
  expect((await request.get("/api/transfers/1/approve")).status()).toBe(404);
});

test("repassa o status de erro da API", async ({ request }) => {
  const response = await request.post("/api/transfers/409/ship");
  expect(response.status()).toBe(409);
  expect(await response.json()).toEqual({ detail: "Cannot ship a transfer that is Requested." });
});
