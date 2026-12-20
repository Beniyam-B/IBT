const fs = require("fs");
const path = require("path");
const out = path.join(process.cwd(), "tests");
fs.mkdirSync(path.join(out, "assets"), { recursive: true });

function ev(listen, source) {
  return { listen, script: { type: "text/javascript", exec: source.trim().split("\n") } };
}
function req(name, method, route, o = {}) {
  const r = { method, header: [], url: `{{baseUrl}}${route}` };
  if (o.auth === "customer") r.auth = { type: "bearer", bearer: [{ key: "token", value: "{{accessToken}}", type: "string" }] };
  if (o.auth === "second") r.auth = { type: "bearer", bearer: [{ key: "token", value: "{{secondToken}}", type: "string" }] };
  if (o.auth === "restaurant") r.auth = { type: "bearer", bearer: [{ key: "token", value: "{{restaurantToken}}", type: "string" }] };
  if (o.auth === "none") r.auth = { type: "noauth" };
  if (o.body !== undefined) {
    r.header.push({ key: "Content-Type", value: "application/json" });
    r.body = { mode: "raw", raw: JSON.stringify(o.body, null, 2), options: { raw: { language: "json" } } };
  }
  if (o.form) {
    r.body = { mode: "formdata", formdata: [{ key: "file", type: "file", src: "tests/assets/fake.jpg", contentType: "image/jpeg" }] };
  }
  const item = { name, request: r, event: [] };
  if (o.pre) item.event.push(ev("prerequest", o.pre));
  if (o.test) item.event.push(ev("test", o.test));
  return item;
}

const folders = [
  {
    name: "00 Setup",
    item: [
      req("Register a unique customer", "POST", "/api/v1/auth/register", {
        pre: `const suffix = Math.floor(10000000 + Math.random() * 90000000);\npm.environment.set("testPhone", "09" + suffix);`,
        body: { fullName: "Day 69 Regression Customer", phone: "{{testPhone}}", password: "{{customerPassword}}" },
        test: `pm.test("Customer registration returns 201", () => pm.response.to.have.status(201));\npm.test("Registration returns a customer id", () => pm.expect(pm.response.json().id).to.be.a("number"));`
      }),
      req("Log in and capture the customer token", "POST", "/api/v1/auth/login", {
        body: { phone: "{{testPhone}}", password: "{{customerPassword}}" },
        test: `pm.test("Customer login returns 200", () => pm.response.to.have.status(200));\nconst b = pm.response.json();\npm.test("Login returns an access token", () => pm.expect(b.accessToken).to.be.a("string").and.not.empty);\npm.environment.set("accessToken", b.accessToken);`
      }),
      req("Log in as the second customer", "POST", "/api/v1/auth/login", {
        body: { phone: "0911000002", password: "{{customerPassword}}" },
        test: `pm.test("Second customer login returns 200", () => pm.response.to.have.status(200));\nconst b = pm.response.json();\npm.expect(b.accessToken).to.be.a("string");\npm.environment.set("secondToken", b.accessToken);`
      }),
      req("Log in as the verified restaurant owner", "POST", "/api/v1/auth/login", {
        body: { phone: "0911100001", password: "{{customerPassword}}" },
        test: `pm.test("Restaurant owner login returns 200", () => pm.response.to.have.status(200));\nconst b = pm.response.json();\npm.expect(b.accessToken).to.be.a("string");\npm.environment.set("restaurantToken", b.accessToken);`
      })
    ]
  },
  {
    name: "01 Restaurants and Menu Items",
    item: [
      req("List restaurants with a strict DTO schema", "GET", "/api/v1/restaurants?page=1&limit=20", {
        test: `pm.test("Restaurant list returns 200", () => pm.response.to.have.status(200));\nconst schema = { type: "object", required: ["data", "page", "pageSize", "total"], additionalProperties: false, properties: { page: { type: "integer" }, pageSize: { type: "integer" }, total: { type: "integer" }, data: { type: "array", items: { type: "object", required: ["id", "name", "address", "phone", "isActive", "deliveryFeeEtb"], additionalProperties: false, properties: { id: { type: "integer" }, name: { type: "string" }, address: { type: "string" }, phone: { type: "string" }, isActive: { type: "boolean" }, deliveryFeeEtb: { type: "number" } } } } } };\npm.test("Restaurant list matches the strict schema", () => pm.response.to.have.jsonSchema(schema));\npm.test("Restaurant DTO does not leak ownerAddress", () => { const b = pm.response.json(); if (b.data.length) pm.expect(b.data[0]).not.to.have.property("ownerAddress"); });`
      }),
      req("List menu items with a strict DTO schema", "GET", "/api/v1/menu-items?page=1&limit=20", {
        test: `pm.test("Menu item list returns 200", () => pm.response.to.have.status(200));\nconst schema = { type: "object", required: ["data", "page", "pageSize", "total"], additionalProperties: false, properties: { page: { type: "integer" }, pageSize: { type: "integer" }, total: { type: "integer" }, data: { type: "array", items: { type: "object", required: ["id", "restaurantId", "name", "category", "priceEtb"], additionalProperties: false, properties: { id: { type: "integer" }, restaurantId: { type: "integer" }, name: { type: "string" }, category: { type: "string" }, priceEtb: { type: "number" } } } } } };\npm.test("Menu item list matches the strict schema", () => pm.response.to.have.jsonSchema(schema));`
      }),
      req("Get page one of Bole restaurants", "GET", "/api/v1/restaurants?area=Bole&page=1&limit=1", {
        test: `pm.test("Page one returns 200", () => pm.response.to.have.status(200));\nconst b = pm.response.json();\npm.expect(b.data.length).to.be.greaterThan(0);\npm.environment.set("pageOneRestaurantId", String(b.data[0].id));`
      }),
      req("Get page two and verify it differs", "GET", "/api/v1/restaurants?area=Bole&page=2&limit=1", {
        test: `pm.test("Page two returns 200", () => pm.response.to.have.status(200));\nconst b = pm.response.json();\npm.expect(b.data.length).to.be.greaterThan(0);\npm.test("Page two contains a different restaurant", () => pm.expect(String(b.data[0].id)).not.to.eql(pm.environment.get("pageOneRestaurantId")));`
      }),
      req("Get a restaurant that does not exist", "GET", "/api/v1/restaurants/99999", {
        test: `pm.test("Unknown restaurant returns 404", () => pm.response.to.have.status(404));\npm.test("Response identifies RESTAURANT_NOT_FOUND", () => pm.expect(pm.response.json().code).to.eql("RESTAURANT_NOT_FOUND"));`
      }),
      req("Get a restaurant with a non-numeric id", "GET", "/api/v1/restaurants/not-a-number", {
        test: `pm.test("Non-numeric restaurant id returns 404", () => pm.response.to.have.status(404));`
      })
    ]
  },
  {
    name: "02 Orders and Authorization",
    item: [
      req("Place an order and capture its id", "POST", "/api/v1/orders", {
        auth: "customer",
        body: { restaurantId: 1, menuItemId: 1, quantity: 1, phone: "0911000001", isScheduled: false },
        test: `pm.test("Order creation returns 201", () => pm.response.to.have.status(201));\npm.test("Created order includes a Location header", () => pm.expect(pm.response.headers.get("Location")).to.be.a("string").and.not.empty);\nconst b = pm.response.json();\npm.expect(b.id).to.be.a("number");\npm.environment.set("orderId", String(b.id));`
      }),
      req("Place an order with a missing required field", "POST", "/api/v1/orders", {
        auth: "customer",
        body: { menuItemId: 1, quantity: 1, phone: "0911000001", isScheduled: false },
        test: `pm.test("Missing restaurantId returns 400", () => pm.response.to.have.status(400));\nconst b = pm.response.json();\npm.test("Validation response identifies restaurantId", () => pm.expect(JSON.stringify(b.errors || {}).toLowerCase()).to.include("restaurantid"));`
      }),
      req("Ignore a client-supplied order total", "POST", "/api/v1/orders", {
        auth: "customer",
        body: { restaurantId: 1, menuItemId: 1, quantity: 1, phone: "0911000001", isScheduled: false, totalEtb: 1 },
        test: `pm.test("Order with client-supplied total returns 201", () => pm.response.to.have.status(201));\nconst b = pm.response.json();\npm.test("Server ignores the supplied total and calculates 210 ETB", () => pm.expect(Number(b.totalEtb)).to.eql(210));`
      }),
      req("Read the first customer order as another customer", "GET", "/api/v1/orders/{{orderId}}", {
        auth: "second",
        test: `pm.test("Cross-account order read returns 403", () => pm.response.to.have.status(403));`
      }),
      req("Call a protected endpoint without a token", "GET", "/api/v1/orders/1", {
        auth: "none",
        test: `pm.test("Missing bearer token returns 401", () => pm.response.to.have.status(401));`
      })
    ]
  },
  {
    name: "03 Upload Validation",
    item: [
      req("Reject an executable renamed as a JPG", "POST", "/api/v1/menu-items/1/photo", {
        auth: "restaurant",
        form: true,
        test: `pm.test("Renamed executable upload returns 400", () => pm.response.to.have.status(400));\npm.test("Image signature validation rejects the executable", () => pm.expect(pm.response.json().code).to.eql("FILE_SIGNATURE_MISMATCH"));`
      })
    ]
  },
  {
    name: "98 Authentication Rate Limit",
    item: [
      req("Make the fifth authentication request", "POST", "/api/v1/auth/login", {
        pre: `pm.environment.set("badPassword", "wrong-" + Math.random().toString(36).slice(2));`,
        body: { phone: "0911000001", password: "{{badPassword}}" },
        test: `pm.test("Invalid login before the limit returns 401", () => pm.response.to.have.status(401));`
      }),
      req("Exceed the authentication rate limit", "POST", "/api/v1/auth/login", {
        pre: `pm.environment.set("badPassword", "wrong-" + Math.random().toString(36).slice(2));`,
        body: { phone: "0911000001", password: "{{badPassword}}" },
        test: `pm.test("Rate limit returns 429", () => pm.response.to.have.status(429));\npm.test("429 response includes Retry-After", () => pm.expect(pm.response.headers.get("Retry-After")).to.be.a("string").and.not.empty);`
      })
    ]
  },
  {
    name: "99 Teardown",
    item: [
      req("Cancel the order created by this run", "DELETE", "/api/v1/orders/{{orderId}}", {
        auth: "customer",
        test: `pm.test("Teardown cancels the created order", () => pm.response.to.have.status(204));`
      })
    ]
  }
];

const collection = {
  info: {
    name: "AddisEats Day 69 - API Regression Suite",
    description: "Day 69 regression suite: unique customer setup, twelve API scenarios, strict list schemas, cross-account authorization, upload validation, rate-limit testing, and order teardown.",
    schema: "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  item: folders
};
fs.writeFileSync(path.join(out, "AddisEats.postman_collection.json"), JSON.stringify(collection, null, 2));

const environment = {
  id: "addiseats-day69-local",
  name: "AddisEats Day 69 - Local",
  values: [
    { key: "baseUrl", value: "http://localhost:5217", type: "default", enabled: true },
    { key: "customerPassword", value: "", type: "secret", enabled: true },
    { key: "testPhone", value: "", type: "default", enabled: true },
    { key: "badPassword", value: "", type: "secret", enabled: true },
    { key: "accessToken", value: "", type: "secret", enabled: true },
    { key: "secondToken", value: "", type: "secret", enabled: true },
    { key: "restaurantToken", value: "", type: "secret", enabled: true },
    { key: "orderId", value: "", type: "default", enabled: true },
    { key: "pageOneRestaurantId", value: "", type: "default", enabled: true }
  ],
  _postman_variable_scope: "environment",
  _postman_exported_at: new Date().toISOString(),
  _postman_exported_using: "Day 69 PowerShell setup"
};
fs.writeFileSync(path.join(out, "local.postman_environment.json"), JSON.stringify(environment, null, 2));
console.log("Created the Day 69 collection and environment template.");
