"use client";
import { useCallback, useEffect, useState } from "react";
import { ApiError, request } from "./api-client";

type Result<T> = { key: string; data?: T; error?: ApiError };

export function useResource<T>(path: string | null) {
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState<Result<T> | null>(null);
  const [last, setLast] = useState<T | undefined>(undefined);
  const key = `${path}:${revision}`;
  const refresh = useCallback(() => setRevision((value) => value + 1), []);
  useEffect(() => {
    if (path === null) return;
    const controller = new AbortController();
    request<T>(path, { signal: controller.signal }).then(
      (data) => {
        if (controller.signal.aborted) return;
        setResult({ key, data });
        setLast(data);
      },
      (error) => {
        if (!controller.signal.aborted) setResult({ key, error });
      },
    );
    return () => controller.abort();
  }, [key, path]);
  const current = result?.key === key ? result : null;
  return {
    // Keep the previous data on screen while a refresh is loading, so lists do not flicker.
    data: current ? current.data : revision > 0 ? last : undefined,
    error: current?.error,
    loading: path !== null && !current,
    refresh,
  };
}
