# Kinetic Shield API spec

[`openapi.yaml`](openapi.yaml) is the design-first OpenAPI 3.1 contract for the MVP API. The ASP.NET Core API implements it, and the React client generates its typed client from it.

## View it in Swagger UI

Pick one:

- **Online, no setup:** open the [Swagger Editor](https://editor.swagger.io/) and paste in `openapi.yaml`, or use *File > Import URL* with the file's raw GitHub URL.
- **Locally, from the repo root:**

  ```bash
  npx http-server docs/api -p 8080 -c-1
  ```

  Then open <http://localhost:8080>. The page in [`index.html`](index.html) loads Swagger UI and points it at `openapi.yaml`.
- **Docker:**

  ```bash
  docker run --rm -p 8080:8080 -e SWAGGER_JSON=/spec/openapi.yaml -v "$PWD/docs/api:/spec" swaggerapi/swagger-ui
  ```

Once the API exists (sprint 1), it serves the same document at `/openapi/v1.json` with Swagger UI in development only.

## Lint it

```bash
npx @redocly/cli lint docs/api/openapi.yaml
```

The rules are in [`redocly.yaml`](../../redocly.yaml), and CI runs the same check on every pull request that touches the spec.

## What's in it

About 50 operations across auth, clients, owner portal membership, sites, assets, checklist templates, engagements, results and evidence, findings, reports, the audit trail and health. Each operation lists the roles allowed to call it in `x-roles`.

Endpoints the product spec marks *after MVP* (CPE search, vulnerability alerts, AI recommendations and chat) are left out until their sprint.
