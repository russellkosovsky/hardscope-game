#pragma once
#define CG_EXPORT __attribute__((visibility("default")))
// The game's side: it talks to the helper beside it, which owns the switch. Main thread only. No call waits for the helper, for macOS or for the pad,
// except cg_stop: at most 0.3 s for the helper's answer, and longer only if the click has to be given back from here.
enum { CG_SILENT = 1, CG_NORMAL = 0, CG_REFUSED = -1, CG_NONE = -2, CG_STARTING = -3 }; // refused: not now. none: no such switch here, or no helper; nothing is silenced any more this session
CG_EXPORT int cg_start(const char *folder); // starts the helper; what a crash may have left is repaired at once, by both
CG_EXPORT int cg_want(int silent);          // every frame; returns one of the states above
CG_EXPORT void cg_give_back(void);          // force the normal click on, whatever anyone remembers
CG_EXPORT void cg_stop(void);               // gives the click back and lets the helper go
