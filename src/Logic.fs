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

let update (state: AppState) (event: Event) (config: ExtensionConfig) : AppState * Cmd list =
    match state with
    | AppState.Idle ->
        match event with
        | Event.MouseOverText target ->
            AppState.Hovering (target, 0), [ Cmd.StartTimer (target, config.HoverDelayMs) ]
        | _ ->
            AppState.Idle, []

    | AppState.Hovering (target, timerId) ->
        match event with
        | Event.MouseLeave ->
            AppState.Idle, [ Cmd.CancelTimer timerId ]
        | Event.MouseMoveText newTarget ->
            if newTarget.OriginalText = target.OriginalText then
                AppState.Hovering (target, timerId), []
            else
                AppState.Hovering (newTarget, 0), [ Cmd.CancelTimer timerId; Cmd.StartTimer (newTarget, config.HoverDelayMs) ]
        | Event.HoverTimeout t ->
            // abortControllerは副作用側で生成して割り当てるためここではnullプレースホルダーを使用
            AppState.Translating (t, null), [ Cmd.StartTranslation t ]
        | _ ->
            state, []

    | AppState.Translating (target, abortController) ->
        match event with
        | Event.MouseLeave ->
            AppState.Idle, [ Cmd.CancelTranslation abortController ]
        | Event.TranslationSuccess (t, text) ->
            AppState.Displaying (t, text), [ Cmd.ShowTooltip (t, text) ]
        | Event.TranslationFailure err ->
            AppState.Error err, [ Cmd.HideTooltip ]
        | _ ->
            state, []

    | AppState.Displaying (target, text) ->
        match event with
        | Event.MouseLeave ->
            AppState.Idle, [ Cmd.HideTooltip ]
        | Event.MouseOverText newTarget ->
            AppState.Hovering (newTarget, 0), [ Cmd.HideTooltip; Cmd.StartTimer (newTarget, config.HoverDelayMs) ]
        | _ ->
            state, []

    | AppState.Error err ->
        match event with
        | Event.MouseOverText newTarget ->
            AppState.Hovering (newTarget, 0), [ Cmd.StartTimer (newTarget, config.HoverDelayMs) ]
        | Event.MouseLeave ->
            AppState.Idle, []
        | _ ->
            state, []
