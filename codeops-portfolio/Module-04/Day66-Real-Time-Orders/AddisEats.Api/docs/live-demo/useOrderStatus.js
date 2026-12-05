// useOrderStatus.js - a React hook for the Module 3 Next.js frontend.
// Copy it into the project (for example /hooks) and install the client:  npm install @microsoft/signalr
import { useEffect, useState } from "react";
import * as signalR from "@microsoft/signalr";

const API = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5217";

export function useOrderStatus(orderId, getAccessToken) {
  const [status, setStatus] = useState(null);
  const [connection, setConnection] = useState("connecting");

  useEffect(() => {
    if (!orderId) return;

    const hub = new signalR.HubConnectionBuilder()
      // a function, not a value: it is called again on every connect and reconnect, so a refreshed token is picked up
      .withUrl(`${API}/hubs/orders`, { accessTokenFactory: () => getAccessToken() })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .build();

    // REFETCH-FN-PLACEHOLDER
    hub.on("OrderStatusChanged", p => setStatus(p.status));
    hub.onreconnecting(() => setConnection("reconnecting"));
    hub.onreconnected(async () => {
      setConnection("connected");
      await hub.invoke("Watch", orderId);   // a reconnection is a new connection with no groups: re-join or the socket stays silent
    });
    hub.onclose(() => setConnection("offline"));

    hub
      .start()
      .then(() => { setConnection("connected"); return hub.invoke("Watch", orderId); })
      // FIRSTFETCH-PLACEHOLDER
      .catch(() => setConnection("offline"));

    // stop when the component unmounts, or a page the user left keeps a socket open
    return () => { hub.stop(); };
  }, [orderId]);

  return { status, connection };
}