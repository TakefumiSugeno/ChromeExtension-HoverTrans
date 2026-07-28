module HoverTrans.Tests.LogicTests

open Xunit
open FsUnit
open Domain
open Logic

// テスト用のダミーデータ
let dummyConfig = {
    HoverDelayMs = 500
    Unit = TargetUnit.Sentence
    PreferredApi = TranslationApi.BuiltInAi
    MyMemoryEmail = ""
}

let dummyTarget1 = {
    OriginalText = "Hello world."
    ClientX = 100.0
    ClientY = 150.0
    BoundingRect = (10.0, 20.0, 100.0, 30.0)
}

let dummyTarget2 = {
    OriginalText = "F# is fun."
    ClientX = 200.0
    ClientY = 250.0
    BoundingRect = (15.0, 25.0, 120.0, 35.0)
}

[<Fact>]
let ``Idle state: MouseOverText transitions to Hovering and starts timer`` () =
    let state = AppState.Idle
    let event = Event.MouseOverText dummyTarget1
    let nextState, cmds = update state event dummyConfig
    
    // アサーション
    match nextState with
    | AppState.Hovering (target, _) -> target |> should equal dummyTarget1
    | _ -> failwith "Expected Hovering state"
    
    cmds |> should equal [ Cmd.StartTimer (dummyTarget1, 500) ]

[<Fact>]
let ``Idle state: Other events keep Idle state and emit no commands`` () =
    let state = AppState.Idle
    let events = [ Event.MouseLeave; Event.HoverTimeout dummyTarget1; Event.TranslationFailure (NetworkError "fail") ]
    
    for event in events do
        let nextState, cmds = update state event dummyConfig
        nextState |> should equal AppState.Idle
        cmds |> should be Empty

[<Fact>]
let ``Hovering state: MouseLeave transitions to Idle and cancels timer`` () =
    let timerId = 123
    let state = AppState.Hovering (dummyTarget1, timerId)
    let event = Event.MouseLeave
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should equal [ Cmd.CancelTimer timerId ]

[<Fact>]
let ``Hovering state: MouseMoveText with different target cancels old timer and starts new one`` () =
    let timerId = 123
    let state = AppState.Hovering (dummyTarget1, timerId)
    let event = Event.MouseMoveText dummyTarget2
    let nextState, cmds = update state event dummyConfig
    
    match nextState with
    | AppState.Hovering (target, _) -> target |> should equal dummyTarget2
    | _ -> failwith "Expected Hovering state"
    
    cmds |> should equal [ Cmd.CancelTimer timerId; Cmd.StartTimer (dummyTarget2, 500) ]

[<Fact>]
let ``Hovering state: MouseMoveText with same target does nothing`` () =
    let timerId = 123
    let state = AppState.Hovering (dummyTarget1, timerId)
    let event = Event.MouseMoveText dummyTarget1
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal (AppState.Hovering (dummyTarget1, timerId))
    cmds |> should be Empty

[<Fact>]
let ``Hovering state: HoverTimeout transitions to Translating and starts translation`` () =
    let timerId = 123
    let state = AppState.Hovering (dummyTarget1, timerId)
    let event = Event.HoverTimeout dummyTarget1
    let nextState, cmds = update state event dummyConfig
    
    match nextState with
    | AppState.Translating (target, _) -> target |> should equal dummyTarget1
    | _ -> failwith "Expected Translating state"
    
    cmds |> should equal [ Cmd.StartTranslation dummyTarget1 ]

[<Fact>]
let ``Translating state: MouseLeave transitions to Idle and cancels translation`` () =
    let abortController = obj()
    let state = AppState.Translating (dummyTarget1, abortController)
    let event = Event.MouseLeave
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should equal [ Cmd.CancelTranslation abortController ]

[<Fact>]
let ``Translating state: TranslationSuccess transitions to Displaying and shows tooltip`` () =
    let abortController = obj()
    let state = AppState.Translating (dummyTarget1, abortController)
    let event = Event.TranslationSuccess (dummyTarget1, "こんにちは世界")
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal (AppState.Displaying (dummyTarget1, "こんにちは世界"))
    cmds |> should equal [ Cmd.ShowTooltip (dummyTarget1, "こんにちは世界", false) ]

[<Fact>]
let ``Translating state: TranslationFailure transitions to Error and shows error tooltip`` () =
    let abortController = obj()
    let state = AppState.Translating (dummyTarget1, abortController)
    let err = TranslationError.NetworkError "API Error"
    let event = Event.TranslationFailure err
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal (AppState.Error err)
    cmds |> should equal [ Cmd.ShowErrorTooltip (dummyTarget1, "API Error", false) ]

[<Fact>]
let ``Translating state: TranslationFailure with SameLanguage transitions to Error and hides tooltip`` () =
    let abortController = obj()
    let state = AppState.Translating (dummyTarget1, abortController)
    let err = TranslationError.SameLanguage
    let event = Event.TranslationFailure err
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal (AppState.Error err)
    cmds |> should equal [ Cmd.HideTooltip ]

[<Fact>]
let ``Displaying state: MouseLeave transitions to Idle and hides tooltip`` () =
    let state = AppState.Displaying (dummyTarget1, "こんにちは世界")
    let event = Event.MouseLeave
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should equal [ Cmd.HideTooltip ]

[<Fact>]
let ``Displaying state: MouseOverText transitions to Hovering, hides tooltip and starts timer`` () =
    let state = AppState.Displaying (dummyTarget1, "こんにちは世界")
    let event = Event.MouseOverText dummyTarget2
    let nextState, cmds = update state event dummyConfig
    
    match nextState with
    | AppState.Hovering (target, _) -> target |> should equal dummyTarget2
    | _ -> failwith "Expected Hovering state"
    
    cmds |> should equal [ Cmd.HideTooltip; Cmd.StartTimer (dummyTarget2, 500) ]

[<Fact>]
let ``Error state: MouseOverText transitions to Hovering, hides tooltip and starts timer`` () =
    let state = AppState.Error (TranslationError.NetworkError "API Error")
    let event = Event.MouseOverText dummyTarget1
    let nextState, cmds = update state event dummyConfig
    
    match nextState with
    | AppState.Hovering (target, _) -> target |> should equal dummyTarget1
    | _ -> failwith "Expected Hovering state"
    
    cmds |> should equal [ Cmd.HideTooltip; Cmd.StartTimer (dummyTarget1, 500) ]

[<Fact>]
let ``Error state: MouseLeave transitions to Idle and hides tooltip`` () =
    let state = AppState.Error (TranslationError.NetworkError "API Error")
    let event = Event.MouseLeave
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should equal [ Cmd.HideTooltip ]

[<Fact>]
let ``Error state: SelectionCleared transitions to Idle and hides tooltip`` () =
    let state = AppState.Error (TranslationError.NetworkError "API Error")
    let event = Event.SelectionCleared
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should equal [ Cmd.HideTooltip ]

[<Fact>]
let ``Any state: TextSelected transitions to SelectedTranslating and starts translation`` () =
    // 1. From Idle
    let s1, c1 = update AppState.Idle (Event.TextSelected dummyTarget1) dummyConfig
    match s1 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget1
    | _ -> failwith "Expected SelectedTranslating"
    c1 |> should equal [ Cmd.StartTranslation dummyTarget1 ]

    // 2. From Hovering
    let timerId = 123
    let s2, c2 = update (AppState.Hovering (dummyTarget1, timerId)) (Event.TextSelected dummyTarget2) dummyConfig
    match s2 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c2 |> should equal [ Cmd.CancelTimer timerId; Cmd.StartTranslation dummyTarget2 ]

    // 3. From Translating
    let ac = obj()
    let s3, c3 = update (AppState.Translating (dummyTarget1, ac)) (Event.TextSelected dummyTarget2) dummyConfig
    match s3 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c3 |> should equal [ Cmd.CancelTranslation ac; Cmd.StartTranslation dummyTarget2 ]

    // 4. From Displaying
    let s4, c4 = update (AppState.Displaying (dummyTarget1, "訳")) (Event.TextSelected dummyTarget2) dummyConfig
    match s4 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c4 |> should equal [ Cmd.HideTooltip; Cmd.StartTranslation dummyTarget2 ]

    // 5. From SelectedTranslating (re-selection)
    let s5, c5 = update (AppState.SelectedTranslating (dummyTarget1, ac)) (Event.TextSelected dummyTarget2) dummyConfig
    match s5 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c5 |> should equal [ Cmd.CancelTranslation ac; Cmd.StartTranslation dummyTarget2 ]

    // 6. From SelectedDisplaying (re-selection)
    let s6, c6 = update (AppState.SelectedDisplaying (dummyTarget1, "訳")) (Event.TextSelected dummyTarget2) dummyConfig
    match s6 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c6 |> should equal [ Cmd.HideTooltip; Cmd.StartTranslation dummyTarget2 ]

    // 7. From Error
    let s7, c7 = update (AppState.Error (TranslationError.NetworkError "API Error")) (Event.TextSelected dummyTarget2) dummyConfig
    match s7 with
    | AppState.SelectedTranslating (t, _) -> t |> should equal dummyTarget2
    | _ -> failwith "Expected SelectedTranslating"
    c7 |> should equal [ Cmd.HideTooltip; Cmd.StartTranslation dummyTarget2 ]

[<Fact>]
let ``SelectedTranslating state: translation success and failure transitions`` () =
    let ac = obj()
    let state = AppState.SelectedTranslating (dummyTarget1, ac)
    
    // Success
    let s1, c1 = update state (Event.TranslationSuccess (dummyTarget1, "訳")) dummyConfig
    s1 |> should equal (AppState.SelectedDisplaying (dummyTarget1, "訳"))
    c1 |> should equal [ Cmd.ShowTooltip (dummyTarget1, "訳", true) ]

    // Failure (SameLanguage)
    let s2, c2 = update state (Event.TranslationFailure SameLanguage) dummyConfig
    s2 |> should equal (AppState.Error SameLanguage)
    c2 |> should equal [ Cmd.HideTooltip ]

    // Failure (NetworkError)
    let s3, c3 = update state (Event.TranslationFailure (NetworkError "API Limit")) dummyConfig
    s3 |> should equal (AppState.Error (NetworkError "API Limit"))
    c3 |> should equal [ Cmd.ShowErrorTooltip (dummyTarget1, "API Limit", true) ]

[<Fact>]
let ``SelectedTranslating state: SelectionCleared transitions to Idle and cancels translation`` () =
    let ac = obj()
    let state = AppState.SelectedTranslating (dummyTarget1, ac)
    let s, c = update state Event.SelectionCleared dummyConfig
    s |> should equal AppState.Idle
    c |> should equal [ Cmd.CancelTranslation ac; Cmd.HideTooltip ]

[<Fact>]
let ``SelectedTranslating state: hover events are ignored`` () =
    let ac = obj()
    let state = AppState.SelectedTranslating (dummyTarget1, ac)
    let events = [ Event.MouseOverText dummyTarget2; Event.MouseMoveText dummyTarget2; Event.MouseLeave ]
    
    for event in events do
        let s, c = update state event dummyConfig
        s |> should equal state
        c |> should be Empty

[<Fact>]
let ``SelectedDisplaying state: SelectionCleared transitions to Idle and hides tooltip`` () =
    let state = AppState.SelectedDisplaying (dummyTarget1, "訳")
    let s, c = update state Event.SelectionCleared dummyConfig
    s |> should equal AppState.Idle
    c |> should equal [ Cmd.HideTooltip ]

[<Fact>]
let ``SelectedDisplaying state: hover events are ignored`` () =
    let state = AppState.SelectedDisplaying (dummyTarget1, "訳")
    let events = [ Event.MouseOverText dummyTarget2; Event.MouseMoveText dummyTarget2; Event.MouseLeave ]
    
    for event in events do
        let s, c = update state event dummyConfig
        s |> should equal state
        c |> should be Empty

