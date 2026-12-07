import type { ReactNode } from "react";
import { Icon } from "./icon";

export function Loading({ label = "Carregando…" }: { label?: string }) {
  return (
    <div className="loading-state" role="status">
      <span className="spinner" />
      {label}
    </div>
  );
}

export function Failure({
  message,
  retry,
}: {
  message: string;
  retry?: () => void;
}) {
  return (
    <div className="notice error" role="alert">
      <Icon name="info" />
      <div>
        <p>{message}</p>
        {retry && (
          <button type="button" className="text-button" onClick={retry}>
            Tentar novamente
          </button>
        )}
      </div>
    </div>
  );
}

export function Success({
  message,
  onClose,
}: {
  message: string;
  onClose: () => void;
}) {
  return (
    <div className="notice success" role="status">
      <Icon name="check" />
      <p>{message}</p>
      <button
        type="button"
        className="icon-button"
        aria-label="Fechar aviso"
        onClick={onClose}
      >
        <Icon name="close" size={16} />
      </button>
    </div>
  );
}

export function EmptyState({
  title,
  text,
  children,
}: {
  title: string;
  text: string;
  children?: ReactNode;
}) {
  return (
    <section className="empty-state">
      <h2>{title}</h2>
      <p>{text}</p>
      {children}
    </section>
  );
}
