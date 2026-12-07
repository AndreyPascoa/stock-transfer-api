"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, type ReactNode } from "react";
import { useResource } from "@/lib/use-resource";
import type { Transfer } from "@/lib/types";
import { Icon, type IconName } from "./icon";

const links: { href: string; label: string; icon: IconName }[] = [
  { href: "/", label: "Reposição", icon: "pulse" },
  { href: "/transferencias", label: "Transferências", icon: "transfer" },
  { href: "/estoque", label: "Estoque por loja", icon: "box" },
];

function isActive(pathname: string, href: string) {
  return href === "/" ? pathname === "/" : pathname.startsWith(href);
}

function PendingCount() {
  const pending = useResource<Transfer[]>("/transfers?status=Requested");
  const { refresh } = pending;
  useEffect(() => {
    window.addEventListener("transfers-changed", refresh);
    return () => window.removeEventListener("transfers-changed", refresh);
  }, [refresh]);
  const waiting = pending.data?.length ?? 0;
  if (!waiting) return null;
  return (
    <span className="nav-count" aria-label={`${waiting} aguardando aprovação`}>
      {waiting}
    </span>
  );
}

export function AppShell({ children }: { children: ReactNode }) {
  const pathname = usePathname();

  return (
    <div className="app-shell">
      <a href="#conteudo" className="skip-link">
        Pular para o conteúdo
      </a>
      <nav className="sidebar" aria-label="Menu principal">
        <Link href="/" className="brand">
          <span className="brand-mark">
            <Icon name="transfer" />
          </span>
          Stock Transfer
        </Link>
        {links.map((link) => {
          const active = isActive(pathname, link.href);
          return (
            <Link
              key={link.href}
              href={link.href}
              className={`nav-item${active ? " active" : ""}`}
              aria-current={active ? "page" : undefined}
            >
              <Icon name={link.icon} />
              <span className="nav-label">{link.label}</span>
              {/* Remounts on every page change, so the count follows approvals made elsewhere. */}
              {link.href === "/transferencias" && <PendingCount key={pathname} />}
            </Link>
          );
        })}
      </nav>
      <main id="conteudo" className="content">
        {children}
      </main>
    </div>
  );
}
