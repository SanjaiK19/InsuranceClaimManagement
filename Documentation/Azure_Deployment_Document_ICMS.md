# Azure Implementation and Deployment Record

**Project:** Insurance Claim Management System (ClaimSphere)  
**Evidence snapshot:** 11 December 2026

Prepared from the supplied Azure portal screenshots and the implementation and deployment files in this repository.

> **Evidence note:** This record distinguishes Azure portal observations from repository implementation details. Screenshots demonstrate the resources and successful activity visible at capture time; they do not prove every setting, release pipeline, database operation, or end-to-end business outcome.

## 1. Executive summary

The supplied evidence shows a development environment in resource group `rg-claimsphere-dev`, South India, with separate MVC and API App Services, an Azure Function, a stateful Logic App, and a Storage Account Event Grid subscription. The two Web Apps are shown running on .NET 9 and B1 App Service Plans. The Function portal reports three successful `ProcessClaim` invocations and zero errors in the last 30 days. The Logic App run-history screenshots show successful runs; the Event Grid metrics show one matched and one delivered event in the selected one-day view.

The repository implements the matching MVC-to-API-to-Azure processing design and includes Function, Logic App, and deployment configuration. Some operational details visible in the Azure designer differ from the checked-in workflow template; reconcile the deployed workflow and source before the next release.

## 2. Azure environment inventory

Values below are transcribed from the supplied portal screenshots. Subscription ID, user email, and the Logic App callback URL are intentionally omitted or redacted.

### Scope and location

- **Resource group:** `rg-claimsphere-dev`
- **Subscription display name:** `NET-AZ-25`
- **Region:** South India

### Application hosting

- **MVC Web App:** `claimsphere-mvc-dev`; Linux; .NET 9.0; status **Running**; B1 plan `ASP-rgclaimspheredev-a16a`. The overview also reports runtime status **Issues Detected** and **Health Check Not Configured**.
- **API Web App:** `claimsphere-api-dev`; Windows; .NET v9.0; status **Running**; B1 plan `ASP-rgclaimspheredev-93f7`. Health Check is shown as **Not Configured**.

### Event-driven services

- **Function App:** `func-claimsphere-dev`; `ProcessClaim` function. The invocation blade shows 3 successes and 0 errors for the last 30 days; visible results are HTTP 200.
- **Logic App:** `logic-claimsphere-dev`; enabled, stateful workflow, 1 trigger and 10 actions. The overview reports 1 successful and 0 failed runs in the last 24 hours.
- **Event subscription:** `evsub-claimsphere-dev`; topic type Storage Account. The selected one-day metrics show 1 matched event and 1 delivered event.

The Storage Account name is visible in the supplied portal image; it is not repeated here because the deployment record only needs the confirmed topic relationship.

## 3. Application implementation and deployment

### Application layout

The repository README describes a two-Web-App architecture: the Razor MVC application calls the API over HTTPS; the API owns authentication, role/ownership checks, business operations, and EF Core data access; the Core project is a shared library, not a separately hosted service. This aligns with the two distinct Web Apps shown in Azure.

- The MVC project is published to `claimsphere-mvc-dev`; the API project is published to `claimsphere-api-dev`. The screenshots establish the Azure targets and runtime/OS selections, but do not show the build artifact, deployment method, commit, or publish log.
- Both portal overviews show .NET 9. The source projects target .NET 9; this runtime reached end of support on 10 November 2026. Plan an upgrade to a supported .NET release and validate the Azure stack before production use.
- Both Web App screenshots show B1 plans, but separate plan names and differing operating systems are visible. Do not assume the plans are shared.

### Claim processing implementation

The isolated .NET Azure Functions project defines `ProcessClaim` as a function-authorized HTTP POST at `/api/claims/process`. The request contains a `submissionId`. The processor reads the request snapshot and evidence from Blob Storage, validates against SQL-backed records, and transactionally records `ValidationPassed` or `ValidationRejected` outcomes. The Function returns HTTP 200 for a processed outcome, HTTP 400 for invalid input, and HTTP 503 for retryable missing-commit, storage, or database failures. Completed submissions are not applied twice; the Function does not reserve or pay coverage.

The Function invocation screenshot provides direct operational evidence (3 successful invocations, 0 errors, HTTP 200 results). It does not expose a test payload or prove a particular claim decision or email receipt.

### Event workflow and notification

The portal designer shows an HTTP request trigger, condition branches, a For each event stage, `Process claim`, `Parse JSON`, a validation condition, and a `Send an email (V2)` action. The run-history view lists successful runs and the selected run shows successful action markers. The repository template defines Event Grid subscription validation, filters BlobCreated request JSON events, invokes the Function with exponential retry, and sends a generic notification for validation outcomes.

**Difference to reconcile:** the supplied designer screenshot includes a `Parse JSON` action, while the checked-in [`Deployment/logicapp.workflow.definition.json`](../Deployment/logicapp.workflow.definition.json) does not explicitly define that action. Compare the deployed definition with the checked-in template and keep a reviewed, tested source of truth. The screenshot does not expose the subscription filter settings or confirm that an email reached its recipient.

### Deployment record

The evidence supports that the Azure resources existed and were active at screenshot time. It does not record an exact provisioning or publishing sequence. A repeatable release should publish the MVC, API, and Function outputs independently; configure the documented app settings and identity/network access; then verify the Event Grid-to-Logic App-to-Function path. [`Deployment/SETUP.md`](../Deployment/SETUP.md) contains the project-specific commands, settings matrix, and operational checks.

The deployment flow represented by the repository is:

```mermaid
flowchart LR
    Browser --> MVC["MVC Web App"]
    MVC -->|HTTPS| API["API Web App"]
    API --> Core["Core services / EF Core"]
    Core --> SQL[(Azure SQL)]
    Core --> Blob["Private Blob Storage"]
    Blob -->|request JSON event| EG[Event Grid]
    EG --> LA["Logic App"]
    LA -->|submission ID| FN["Azure Function"]
    FN --> Blob
    FN --> SQL
    LA --> Email["Email notification"]
```

## 4. Verification evidence and limitations

- **App Services:** portal status is Running for both applications. MVC runtime status separately reports Issues Detected; both screenshots report no configured Health Check. Confirm application routes and inspect logs before treating Running as application health.
- **Function:** 3 successful invocations and 0 errors over the last 30 days; the visible entries return HTTP 200 and complete in approximately 2.4–2.6 seconds.
- **Logic App:** overview reports one success and zero failures in the last 24 hours; run-history screenshot displays multiple succeeded runs. This demonstrates workflow execution, not a complete set of claim acceptance/rejection test cases.
- **Event Grid:** one matched and one delivered event in the selected one-day metrics window. This supports delivery activity but is not a full event-filter or dead-letter validation.
- **Not evidenced in the supplied screenshots:** Azure SQL database/migration state; Blob container privacy and role assignments; managed identities and secret storage; network restrictions; email delivery; end-user MVC journey; publish pipeline; and production monitoring/alerts.

### Operational follow-up

- Investigate the MVC App Service runtime warning; configure and verify a health endpoint for both Web Apps.
- Upgrade from .NET 9, which is out of support as of this report date; test a supported target framework and Azure runtime before redeploying.
- Reconcile the deployed Logic App with its checked-in JSON template, validate Event Grid subject filters and subscription validation, and test retry/dead-letter behavior.
- Capture redacted SQL, storage privacy/RBAC, identity, deployment, application health, and notification evidence. Never include connection strings, function keys, signed callback URLs, or user account details.

## 5. Screenshot evidence

The supplied Azure portal screenshots are embedded below. Personal account identifiers and subscription IDs are redacted; the Event Grid screenshot also redacts the Logic App callback URL.

### Azure Web Apps

![claimsphere-mvc-dev overview: resource group, South India, Linux, .NET 9, B1 plan, Running status, and runtime warning.](./azure-deployment-assets/mvc-overview.png)

*Figure 1. `claimsphere-mvc-dev` App Service overview.*

![claimsphere-api-dev overview: resource group, South India, Windows, .NET 9, B1 plan, and Running status.](./azure-deployment-assets/api-overview.png)

*Figure 2. `claimsphere-api-dev` App Service overview.*

### Function invocation evidence

![ProcessClaim invocation metrics and recent HTTP 200 successes; 3 successful and 0 failed invocations over the last 30 days.](./azure-deployment-assets/function-invocations.png)

*Figure 3. `ProcessClaim` invocation metrics and recent results. The capture does not show request bodies or credentials.*

### Logic App configuration and run history

![logic-claimsphere-dev overview and successful run-history entries.](./azure-deployment-assets/logicapp-overview.png)

*Figure 4. `logic-claimsphere-dev` overview and run history.*

![Logic App designer showing request trigger, conditions, claim-processing path, JSON parsing, and email action.](./azure-deployment-assets/logicapp-designer.png)

*Figure 5. Logic App workflow designer.*

![Selected Logic App run: succeeded, with green success indicators on the processing path and notification action.](./azure-deployment-assets/logicapp-run-detail.png)

*Figure 6. Selected successful Logic App run.*

### Event Grid delivery evidence

![evsub-claimsphere-dev metrics for the Storage Account topic: one matched and one delivered event in the selected one-day window. Webhook callback URL redacted.](./azure-deployment-assets/eventgrid-metrics.png)

*Figure 7. Event Grid subscription metrics. The webhook callback URL is redacted.*

## Repository references

- [`README.md`](../README.md) - architecture and verification status.
- [`Deployment/SETUP.md`](../Deployment/SETUP.md) - Azure resource plan, configuration, publishing commands, and verification checklist.
- [`Deployment/logicapp.workflow.definition.json`](../Deployment/logicapp.workflow.definition.json) - Logic App workflow template; not, by itself, proof of the deployed definition.
- [`InsuranceClaimManagementSystem.Functions/ProcessClaimFunction.cs`](../InsuranceClaimManagementSystem.Functions/ProcessClaimFunction.cs) and [`InsuranceClaimManagementSystem.Core/Services/ClaimSubmissionProcessor.cs`](../InsuranceClaimManagementSystem.Core/Services/ClaimSubmissionProcessor.cs) - Function endpoint and processing behavior.
