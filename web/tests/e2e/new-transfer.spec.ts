import { expect, test } from "@playwright/test";
import { mockApi } from "./fixtures";

const prefilled = "/transferencias/nova?produto=1&destino=2";

test("sugere a origem da mesma cidade e desabilita quem não pode enviar", async ({ page }) => {
  await mockApi(page);
  await page.goto(prefilled);

  const origins = page.getByRole("radiogroup", { name: "Loja de origem" });
  await expect(origins.getByRole("radio")).toHaveCount(3);
  await expect(origins.locator("label").first()).toContainText("Sorocaba Centro");
  await expect(origins.locator("label").first()).toContainText("sugerida");
  await expect(origins.getByRole("radio", { name: /Itu/ })).toBeDisabled();
  await expect(page.getByRole("button", { name: "Usar o que falta (40)" })).toBeVisible();
});

test("valida a quantidade enquanto a pessoa digita", async ({ page }) => {
  const sent = await mockApi(page);
  await page.goto(prefilled);
  await page.getByRole("radio", { name: /Sorocaba Centro/ }).check();
  const help = page.locator("#quantidade-ajuda");

  await page.getByRole("spinbutton", { name: "Quantidade" }).fill("30");
  await expect(help).toContainText("vai ficar com 90 un., abaixo do mínimo de 100");

  await page.getByRole("spinbutton", { name: "Quantidade" }).fill("200");
  await expect(help).toContainText("só pode enviar 120 unidades");
  await expect(page.getByRole("spinbutton", { name: "Quantidade" })).toHaveAttribute("aria-invalid", "true");

  await page.getByRole("button", { name: "Solicitar transferência" }).click();
  expect(sent.some((call) => call.method === "POST")).toBe(false);
});

test("solicita a transferência e volta para a lista", async ({ page }) => {
  const sent = await mockApi(page);
  await page.goto(prefilled);

  await page.getByRole("radio", { name: /Sorocaba Centro/ }).check();
  await page.getByRole("button", { name: "Aumentar quantidade" }).click();
  await page.getByLabel(/Observação/).fill("Promoção de fim de semana");
  await expect(page.getByText("2 un. de CEM-50 · Sorocaba Centro → Sorocaba Campolim")).toBeVisible();
  await page.getByRole("button", { name: "Solicitar transferência" }).click();

  await expect(page).toHaveURL(/\/transferencias\?id=9&criada=1/);
  await expect(page.getByRole("status").filter({ hasText: "Transferência solicitada" })).toBeVisible();
  expect(sent.find((call) => call.method === "POST")?.body).toEqual({
    productId: 1,
    originStoreId: 1,
    destinationStoreId: 2,
    quantity: 2,
    note: "Promoção de fim de semana",
  });
});

test("mostra a recusa da API sem perder o que foi preenchido", async ({ page }) => {
  await mockApi(page, {
    "POST /transfers": (route) =>
      route.fulfill({
        status: 409,
        json: { detail: "Not enough stock: requested 2, available 1." },
      }),
  });
  await page.goto(`${prefilled}&origem=1&quantidade=2`);

  await page.getByRole("button", { name: "Solicitar transferência" }).click();

  await expect(page.getByRole("alert").filter({ hasText: "Not enough stock" })).toBeVisible();
  await expect(page.getByRole("spinbutton", { name: "Quantidade" })).toHaveValue("2");
});
