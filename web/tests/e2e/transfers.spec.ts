import { expect, test } from "@playwright/test";
import { mockApi } from "./fixtures";

test("filtra por situação e guarda o filtro na URL", async ({ page }) => {
  await mockApi(page);
  await page.goto("/transferencias");
  await expect(page.getByRole("button", { name: /^Ver transferência/ })).toHaveCount(3);

  await page.getByRole("button", { name: /^Em trânsito/ }).click();
  await expect(page).toHaveURL(/situacao=InTransit/);
  await expect(page.getByRole("button", { name: /^Ver transferência/ })).toHaveCount(1);

  await page.reload();
  await expect(page.getByRole("button", { name: /^Em trânsito/ })).toHaveAttribute("aria-pressed", "true");
  await expect(page.getByRole("button", { name: "Confirmar recebimento" })).toBeVisible();
});

test("mostra só as ações possíveis para cada situação", async ({ page }) => {
  await mockApi(page);
  await page.goto("/transferencias?id=1");
  await expect(page.getByText("Transferência encerrada. Nenhuma ação disponível.")).toBeVisible();

  await page.getByRole("button", { name: "Ver transferência 3" }).click();
  const detail = page.getByRole("complementary");
  await expect(detail.getByRole("button", { name: "Aprovar e reservar 20 un." })).toBeVisible();
  await expect(detail.getByText("Promoção de fim de semana")).toBeVisible();
  await expect(detail.getByText(/Depois de aprovar, ficam 100 un\./)).toBeVisible();
  await expect(detail.getByRole("button", { name: "Confirmar recebimento" })).toHaveCount(0);
});

test("aprova e confirma com uma mensagem", async ({ page }) => {
  const sent = await mockApi(page);
  await page.goto("/transferencias?id=3");

  await page.getByRole("button", { name: "Aprovar e reservar 20 un." }).click();

  await expect(page.getByRole("status").filter({ hasText: "Transferência aprovada" })).toBeVisible();
  expect(sent.some((call) => call.method === "POST" && call.path === "/transfers/3/approve")).toBe(true);
});

test("rejeitar exige um motivo", async ({ page }) => {
  const sent = await mockApi(page);
  await page.goto("/transferencias?id=3");

  await page.getByRole("button", { name: "Rejeitar…" }).click();
  await page.getByRole("button", { name: "Confirmar rejeição" }).click();
  await expect(page.getByRole("alert").filter({ hasText: "Informe o motivo da rejeição." })).toBeVisible();
  expect(sent.some((call) => call.path.endsWith("/reject"))).toBe(false);

  await page.getByLabel("Motivo da rejeição").fill("Estoque reservado para uma obra");
  await page.getByRole("button", { name: "Confirmar rejeição" }).click();
  await expect(page.getByRole("status").filter({ hasText: "Transferência rejeitada" })).toBeVisible();
  expect(sent.find((call) => call.path === "/transfers/3/reject")?.body).toEqual({
    reason: "Estoque reservado para uma obra",
  });
});

test("mostra o conflito quando outra pessoa já mudou a transferência", async ({ page }) => {
  await mockApi(page, {
    "POST /transfers/3/approve": (route) =>
      route.fulfill({
        status: 409,
        json: { detail: "The data was changed by another request. Load it again and retry." },
      }),
  });
  await page.goto("/transferencias?id=3");

  await page.getByRole("button", { name: "Aprovar e reservar 20 un." }).click();

  await expect(page.getByRole("alert").filter({ hasText: "changed by another request" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Aprovar e reservar 20 un." })).toBeEnabled();
});
