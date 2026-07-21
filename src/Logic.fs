module Logic

open Domain

type Cmd =
    | None
    | StartTimer of target: TextTarget * delayMs: int
    | CancelTimer of timerId: int
    | StartTranslation of target: TextTarget
    | CancelTranslation of abortController: obj
    | ShowTooltip of target: TextTarget * text: string * isSelection: bool
    | ShowErrorTooltip of target: TextTarget * message: string * isSelection: bool
    | HideTooltip

let update (state: AppState) (event: Event) (config: ExtensionConfig) : AppState * Cmd list =
    match event with
    | Event.TextSelected target ->
        let cancelCmds =
            match state with
            | AppState.Hovering (_, tId) -> [ Cmd.CancelTimer tId ]
            | AppState.Translating (_, ac) -> [ Cmd.CancelTranslation ac ]
            | AppState.SelectedTranslating (_, ac) -> [ Cmd.CancelTranslation ac ]
            | AppState.Displaying _ -> [ Cmd.HideTooltip ]
            | AppState.SelectedDisplaying _ -> [ Cmd.HideTooltip ]
            | AppState.Error _ -> [ Cmd.HideTooltip ]
            | _ -> []
        AppState.SelectedTranslating (target, null), cancelCmds @ [ Cmd.StartTranslation target ]
    | _ ->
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
                AppState.Translating (t, null), [ Cmd.StartTranslation t ]
            | _ ->
                state, []

        | AppState.Translating (target, abortController) ->
            match event with
            | Event.MouseLeave ->
                AppState.Idle, [ Cmd.CancelTranslation abortController ]
            | Event.TranslationSuccess (t, text) ->
                AppState.Displaying (t, text), [ Cmd.ShowTooltip (t, text, false) ]
            | Event.TranslationFailure err ->
                match err with
                | SameLanguage ->
                    AppState.Error err, [ Cmd.HideTooltip ]
                | NetworkError msg ->
                    AppState.Error err, [ Cmd.ShowErrorTooltip (target, msg, false) ]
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

        | AppState.SelectedTranslating (target, abortController) ->
            match event with
            | Event.TranslationSuccess (t, text) ->
                AppState.SelectedDisplaying (t, text), [ Cmd.ShowTooltip (t, text, true) ]
            | Event.TranslationFailure err ->
                match err with
                | SameLanguage ->
                    AppState.Error err, [ Cmd.HideTooltip ]
                | NetworkError msg ->
                    AppState.Error err, [ Cmd.ShowErrorTooltip (target, msg, true) ]
            | Event.SelectionCleared ->
                AppState.Idle, [ Cmd.CancelTranslation abortController; Cmd.HideTooltip ]
            | _ ->
                state, []

        | AppState.SelectedDisplaying (target, text) ->
            match event with
            | Event.SelectionCleared ->
                AppState.Idle, [ Cmd.HideTooltip ]
            | _ ->
                state, []

        | AppState.Error err ->
            match event with
            | Event.MouseOverText newTarget ->
                AppState.Hovering (newTarget, 0), [ Cmd.HideTooltip; Cmd.StartTimer (newTarget, config.HoverDelayMs) ]
            | Event.MouseLeave ->
                AppState.Idle, [ Cmd.HideTooltip ]
            | Event.SelectionCleared ->
                AppState.Idle, [ Cmd.HideTooltip ]
            | _ ->
                state, []
