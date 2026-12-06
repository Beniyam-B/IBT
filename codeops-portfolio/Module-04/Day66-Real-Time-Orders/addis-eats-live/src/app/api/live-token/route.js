import { getSession } from "@/lib/session";

// Day 66: gives the signed-in browser an access token for the .NET order hub.
// The .NET API has its own users, so this app logs in to it from the server, with a demo account kept in
// .env.local (never in the browser bundle, never committed). When this app's own login moves to the .NET API,
// each user will log in there directly and this route goes away.
const API = process.env.LIVE_API_URL ?? "http://localhost:5217";
let cached = null; // { token, until }: the .NET login is limited to 5 per minute, so one token is shared for 10 minutes

export async function GET() {
  const user = await getSession();
  if (!user) return Response.json({ error: "Not signed in" }, { status: 401 });

  const phone = process.env.LIVE_API_PHONE;
  const password = process.env.LIVE_API_PASSWORD;
  if (!phone || !password) return Response.json({ error: "Live updates are not configured" }, { status: 503 });

  if (!cached || cached.until < Date.now()) {
    const r = await fetch(`${API}/api/v1/auth/login`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ phone, password }),
      cache: "no-store",
    });
    if (!r.ok) return Response.json({ error: "The order service refused the login" }, { status: 502 });
    cached = { token: (await r.json()).accessToken, until: Date.now() + 10 * 60 * 1000 };
  }
  return Response.json({ accessToken: cached.token }, { headers: { "Cache-Control": "no-store" } });
}