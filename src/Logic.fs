module Logic

open Domain

type Cmd =
    | None
    | StartTimer of target: TextTarget * delayMs: int
    | CancelTimer of timerId: int
    | StartTranslation of target: TextTarget
    | CancelTranslation of abortController: obj
    | ShowTooltip of target: TextTarget * text: string
    | HideTooltip

let update (state: AppState) (event: Event) (config: ExtensionConfig) : AppState * Cmd =
    (state, Cmd.None)
