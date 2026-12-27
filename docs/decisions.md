# Decisions and dependency review

[Overview](../README.md) · [Architecture](../ARCHITECTURE.md) · [Milestones](../ROADMAP.md)

**Review date** · 27 December 2026. These are design recommendations. No packages have been installed, locked, audited in a build or approved for redistribution. Confirm current advisories and license files for the exact resolved versions at adoption and before release.

## Preferred choices

| Decision | Reason | Cost or condition |
| --- | --- | --- |
| .NET 10 LTS, C#, WPF and XAML | Windows desktop controls, accessible input and mature data binding. Microsoft's support table lists .NET 10 through 14 November 2028 | Use the current servicing patch and plan an LTS upgrade before end of support. Test Windows 11 x64 first |
| Four production assemblies | A single developer can test the independent learning rules without navigating six projects | Keep namespaces distinct. Split AI or Learning only when a real second consumer, isolation need or deployment boundary appears |
| EF Core 10 SQLite | Relational constraints, tracked migrations and projections fit a single-user library | Inspect generated queries and migrations. Use targeted parameterized SQL for search or a measured bottleneck. Synchronous SQLite work belongs off the dispatcher |
| Direct compatible HTTP adapter | Keeps optional providers replaceable without a vendor dependency | Own the small transport contract, error mapping and stream framing. Test one dialect at a time |
| Local keyword retrieval | Minimal memory and transparent source selection | Compare English and Filipino retrieval misses against a hand-labeled set before considering embeddings |
| One schedule per card | Avoids studying the same item twice through different decks | Use a visible owning deck for default scheduling preferences. Moving ownership requires preview |
| Self-contained x64 portable folder plus a per-user installer | A folder preserves native SQLite assets and simplifies testing on a clean PC | Larger download, runtime patch responsibility and installer maintenance. Evaluate packaging tools at M10. Defer single-file publishing until native extraction is tested |

## Dependency shortlist and adoption gates

| Candidate and evidence | Maintenance and fit | Security, licensing and decision |
| --- | --- | --- |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) · [MIT](https://github.com/CommunityToolkit/dotnet/blob/main/License.md) | Established .NET toolkit. Verify current stable generator and analyzer compatibility on the pinned SDK | Review build-time assets and notices. Prefer only the MVVM package over a full UI framework |
| [EF Core](https://github.com/dotnet/efcore) · [MIT](https://github.com/dotnet/efcore/blob/main/LICENSE.txt) and Microsoft.Data.Sqlite | Keep provider and EF major versions aligned. Review [SQLite migration limits](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations) | Check transitive SQLitePCLRaw bundle, actual native DLL and notices. A current managed package alone is insufficient proof of the native version |
| [SQLite WAL](https://sqlite.org/wal.html) and [online backup](https://sqlite.org/backup.html) | Suitable on local disk. Confirm the native runtime contains the WAL-reset fix, using a current patched release or an explicitly documented backport | Reject an affected native build. Test concurrent reading, checkpoint, disk-full and live backup on the packaged binaries |
| Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging and Windows [ProtectedData](https://learn.microsoft.com/en-us/dotnet/standard/security/how-to-use-data-protection) | Use compatible serviced .NET packages where required. Built-in HttpClient and System.Text.Json handle transport and parsing | Review exact package notices and dependencies. No remote log sink, no body logging, no persisted plaintext credentials |
| [PdfPig](https://github.com/UglyToad/PdfPig) · Apache-2.0 | Page and word extraction fit the citation requirement. Upstream warns of API churn below 1.0 | Pin an exact vetted release behind a parser boundary. Test layout, malformed files and memory. Withhold PDF support if limits cannot be enforced |
| [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) · [MIT](https://github.com/dotnet/Open-XML-SDK/blob/main/LICENSE) | Candidate for DOCX headings and paragraphs without Office automation. Confirm stable release activity and read-only behavior | Test package expansion, external relationships, cancellation and table reading order. Restrict to DOCX inputs |
| [Fsrs.Sharp](https://www.nuget.org/packages/Fsrs.Sharp/) · [upstream MIT](https://github.com/Overmiind/FSRS-Sharp) | A candidate for FSRS-6. Upstream describes parity tests against py-fsrs 6.3.2. Its README distinguishes correctness fixes in 2.0 | Verify the actual package against source, transitive licensing, maintainer activity and reference histories. Do not infer correctness from the README |
| [xUnit](https://github.com/xunit/xunit) · [license and notices](https://github.com/xunit/xunit/blob/main/LICENSE) | Use a supported v3 runner compatible with Windows CI and the selected .NET SDK | Review runner notices and isolate test-only packages from shipped artifacts |

### Adoption procedure

1. Verify publisher, package ID, source tag, release history, issue response, supported frameworks, architecture and any native or build-time assets. Capture evidence with a date and exact version. A stale or unclear package stays behind a gate.
2. Inspect direct and transitive packages, license texts and redistribution requirements. Record required attribution and notices. Use [NuGet auditing](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) and check upstream advisories. Resolve security findings on exposed paths before shipping. Never silently suppress failed audit feeds.
3. Pin approved versions centrally, commit lock files and restore in locked mode. Exercise a clean Windows install, upgrade and rollback. Keep the old dependency usable until the replacement passes its fixtures.
4. For FSRS, independently compare known reference histories with fixed parameters, clock, time units, rounding and fuzz settings. Test serialized restart and projection from an existing review history. Confirm license compatibility for reference data as well as runtime code. If uncertain, choose [Basic intervals v1](learning.md) and retain the raw history.
5. Treat Apache-2.0 as proposed for Synapse. Confirm the owner's choice before applying it. Follow [Apache's guidance](https://www.apache.org/legal/apply-license.html) and preserve third-party notices. A public planning repository alone does not establish an open-source release. Review the project name and original visual identity before wider distribution.

## Evidence for the architecture

- [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy) and [Windows support matrix](https://learn.microsoft.com/en-us/dotnet/core/install/windows) guide the runtime and OS decision.
- [WPF threading](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model) and [Microsoft.Data.Sqlite async limitations](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/async) explain why the UI needs background database work even with task-based commands.
- [OWASP guidance on untrusted content](https://cheatsheetseries.owasp.org/cheatsheets/AI_Agent_Security_Cheat_Sheet.html) informs the separation of document text, model output and application permissions.
- [IES guidance on organizing study](https://ies.ed.gov/ncee/wwc/Docs/PracticeGuide/20072004.pdf) informs retrieval and spaced practice. It does not validate this project's thresholds, labels or proposed intervals.
- [PolyStrata releases](https://github.com/simplexai-labs/PolyStrata/releases), [RustingStrata](https://github.com/RustingStudio/RustingStrata), [llama.cpp server](https://github.com/ggml-org/llama.cpp/tree/master/tools/server), [LM Studio](https://lmstudio.ai/docs/developer/openai-compat) and [Ollama chat](https://docs.ollama.com/api/openai-chat-completions) are starting points for provider checks. Confirm the installed Strata distribution and version independently. The [compatibility matrix](ai.md) records planned experiments only.

## Outstanding decisions

| By when | Decision | Default if unresolved |
| --- | --- | --- |
| Before M1 | Owner approves an explicit implementation scope | Planning stays in effect |
| Before M3 | Scheduler verified against reference and licensing | Use Basic intervals v1, clearly labeled |
| Before M4 | Parser resource isolation passes stress tests | Keep text and paste available, defer any unsafe format |
| Before M5 | Real provider build, model alias and endpoint are known | Configure manually and use the mock for tests |
| Before M6 | Whether remote generation is appropriate for a lesson | Keep offline or local-only, never transmit automatically |
| Before release | Final license, installer technology, signing and support policy | No public binaries or unsupported compatibility claims |
