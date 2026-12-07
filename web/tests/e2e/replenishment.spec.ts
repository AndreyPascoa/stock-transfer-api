import { expect, test } from "@playwright/test";
import { mockApi, suggestions } from "./fixtures";

test("resume o que precisa de ação e lista as sugestões", async ({ page }) => {
  await mockApi(page);
  await page.goto("/");

  const summary = page.getByRole("region", { name: "Resumo" });
  await expect(summary.getByText("Lojas abaixo do mínimo")).toBeVisible();
  await expect(summary.getByText("em 2 produtos")).toBeVisible();
  await expect(summary.getByText("20 un. a caminho")).toBeVisible();
  await expect(summary.getByText("unidades para comprar")).toBeVisible();

  const campolim = page.getByRole("article", { name: "Sorocaba Campolim: CEM-50" });
  await expect(campolim.getByText("Faltam 40 un.")).toBeVisible();
  await expect(campolim.getByText("mesma cidade")).toBeVisible();

  const itu = page.getByRole("article", { name: "Itu: ARG-20" });
  await expect(itu.getByText("sem loja com sobra: precisa comprar")).toBeVisible();
});

test("busca e filtro por loja", async ({ page }) => {
  await mockApi(page);
  await page.goto("/");

  await page.getByLabel("Buscar produto ou SKU").fill("arg");
  await expect(page.getByRole("article")).toHaveCount(1);
  await expect(page.getByRole("article", { name: "Itu: ARG-20" })).toBeVisible();

  await page.getByLabel("Buscar produto ou SKU").clear();
  await page.getByLabel("Filtrar por loja").selectOption({ label: "Sorocaba Campolim" });
  await expect(page.getByRole("article")).toHaveCount(1);

  await page.getByLabel("Buscar produto ou SKU").fill("nada disso");
  await expect(page.getByText("Nenhuma sugestão encontrada")).toBeVisible();
});

test("a sugestão abre o formulário já preenchido", async ({ page }) => {
  await mockApi(page);
  await page.goto("/");

  await page
    .getByRole("link", {
      name: "Solicitar transferência de 40 unidades de Sorocaba Centro para Sorocaba Campolim",
    })
    .click();

  await expect(page).toHaveURL(/produto=1&destino=2&origem=1&quantidade=40/);
  await expect(page.getByRole("spinbutton", { name: "Quantidade" })).toHaveValue("40");
  await expect(page.getByRole("radio", { name: /Sorocaba Centro/ })).toBeChecked();
});

test("mostra o erro da API e permite tentar de novo", async ({ page }) => {
  let failed = false;
  await mockApi(page, {
    "GET /replenishment/suggestions": (route) => {
      if (failed) return route.fulfill({ json: suggestions });
      failed = true;
      return route.fulfill({ status: 503, json: { detail: "O serviço está indisponível." } });
    },
  });
  await page.goto("/");

  await expect(page.getByRole("alert").filter({ hasText: "O serviço está indisponível." })).toBeVisible();
  await page.getByRole("button", { name: "Tentar novamente" }).click();
  await expect(page.getByRole("article")).toHaveCount(2);
});
