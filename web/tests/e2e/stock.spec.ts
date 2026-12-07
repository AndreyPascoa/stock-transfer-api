import { expect, test } from "@playwright/test";
import { mockApi } from "./fixtures";

test("mostra a situação de cada produto da loja escolhida", async ({ page }) => {
  await mockApi(page);
  await page.goto("/estoque?loja=2");

  await expect(page.getByRole("button", { name: "Sorocaba Campolim" })).toHaveAttribute("aria-pressed", "true");
  const table = page.getByRole("region", { name: "Estoque de Sorocaba Campolim" });
  await expect(table.getByText("Abaixo do mínimo")).toBeVisible();
  await expect(table.getByText("Sobra de 35")).toBeVisible();
  await expect(table.getByRole("link", { name: "Pedir reposição de CEM-50" })).toHaveAttribute(
    "href",
    "/transferencias/nova?produto=1&destino=2",
  );
});

test("ajusta a contagem sem ficar abaixo do que está reservado", async ({ page }) => {
  const sent = await mockApi(page);
  await page.goto("/estoque?loja=2");

  await page.getByRole("button", { name: "Ajustar contagem de ARG-20" }).click();
  await page.getByRole("spinbutton", { name: "Contagem" }).fill("10");
  await expect(page.getByRole("alert").filter({ hasText: "não pode ser menor que as 20 unidades reservadas" })).toBeVisible();
  await page.getByRole("button", { name: "Salvar" }).click();
  expect(sent.some((call) => call.method === "PUT")).toBe(false);

  await page.getByRole("spinbutton", { name: "Contagem" }).fill("100");
  await page.getByRole("spinbutton", { name: "Mínimo" }).fill("45");
  await page.getByRole("button", { name: "Salvar" }).click();

  await expect(page.getByRole("status").filter({ hasText: "Contagem de ARG-20 atualizada." })).toBeVisible();
  expect(sent.find((call) => call.method === "PUT")).toEqual({
    method: "PUT",
    path: "/stores/2/stock/2",
    body: { quantity: 100, minimumQuantity: 45 },
  });
});

test("mostra o estado vazio de uma loja sem produtos", async ({ page }) => {
  await mockApi(page, { "GET /stores/3/stock": (route) => route.fulfill({ json: [] }) });
  await page.goto("/estoque?loja=3");

  await expect(page.getByText("Nenhum produto cadastrado nesta loja")).toBeVisible();
});
