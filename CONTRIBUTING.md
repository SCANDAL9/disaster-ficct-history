# Contributing & Issue Workflow

## Bug & Fix Tracking Policy

Every reported defect or visual/gameplay regression must be tracked in its own dedicated GitHub Issue before or alongside implementation:

1. **One Issue per Problem**: Each distinct problem gets its own GitHub Issue with:
   - Clear description of the observed symptom.
   - Verified root cause (file paths, symbols, or scene elements involved).
   - Acceptance criteria to consider it fixed.
2. **Resolution Policy**:
   - Do **not** close an issue automatically upon committing a fix.
   - An issue is marked as **resolved / closed** only after the user explicitly confirms the fix works in the build.
3. **Commits**:
   - Use Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`).
   - Reference the corresponding issue number when applicable (e.g., `fix(ui): ... (#12)`).
