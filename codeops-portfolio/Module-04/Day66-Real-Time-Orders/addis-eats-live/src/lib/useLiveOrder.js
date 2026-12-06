"use client";

import { useEffect } from "react";
import * as signalR from "@microsoft/signalr";

// Day 66: connects the tracking page to the .NET order hub (/hubs/orders).
// The hub speaks .NET status names; this app uses its own words.
const API = process.env.NEXT_PUBLIC_LIVE_API_URL ?? "http://localhost:5217";
const FROM_HUB = {
  Placed: "PENDING",
  Preparing: "PREPARING",
  OnTheWay: "ON THE WAY",
  Delivered: "DELIVERED",
  Cancelled: "CANCELLED",
};

// Asked for a token on every connect and every reconnect, so a refreshed token is picked up automatically.
async function getAccessToken() {
  const r = await fetch("/api/live-token", { cache: "no-store" });
  if (!r.ok) throw new Error("No live token");
  return (await r.json()).accessToken;
}

export function useLiveOrder(orderId, setStatus, setConnection) {
  useEffect(() => {
    if (!orderId) return;
    let stopped = false;
    let lastSequence = 0;

    // The database is the truth and the socket is a convenience over it: after (re)connecting, ask over HTTP.
    const refetch = async () => {
      const token = await getAccessToken();
      const r = await fetch(`${API}/api/v1/orders/${orderId}`, { headers: { Authorization: `Bearer ${token}` } });
      if (r.ok && !stopped) {
        const next = FROM_HUB[(await r.json()).status];
        if (next) setStatus(next);
      }
    };

    const hub = new signalR.HubConnectionBuilder()
      .withUrl(`${API}/hubs/orders`, { accessTokenFactory: getAccessToken })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .build();

    hub.on("OrderStatusChanged", (p) => {
      if (p.sequence && p.sequence <= lastSequence) return; // an older update that arrived late
      lastSequence = p.sequence ?? lastSequence;
      const next = FROM_HUB[p.status];
      if (next) setStatus(next);
    });
    hub.onreconnecting(() => setConnection("reconnecting"));
    hub.onreconnected(async () => {
      setConnection("live");
      await hub.invoke("Watch", orderId); // a reconnection is a new connection with no groups: re-join
      await refetch(); // and fetch the current state: anything sent while we were away is gone
    });
    hub.onclose(() => setConnection("offline"));

    hub
      .start()
      .then(async () => {
        if (stopped) return;
        setConnection("live");
        await hub.invoke("Watch", orderId);
        await refetch();
      })
      .catch(() => {
        if (!stopped) setConnection("offline");
      });

    // stop on unmount, or a page the user left keeps a socket open
    return () => {
      stopped = true;
      hub.stop().catch(() => {});
    };
  }, [orderId, setStatus, setConnection]);
}