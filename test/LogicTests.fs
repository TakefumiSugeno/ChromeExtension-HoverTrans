module HoverTrans.Tests.LogicTests

open Xunit
open FsUnit
open Domain
open Logic

// テスト用のダミーデータ
let dummyConfig = {
    HoverDelayMs = 500
    Unit = TargetUnit.Sentence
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
    cmds |> should equal [ Cmd.ShowTooltip (dummyTarget1, "こんにちは世界") ]

[<Fact>]
let ``Translating state: TranslationFailure transitions to Error and hides tooltip`` () =
    let abortController = obj()
    let state = AppState.Translating (dummyTarget1, abortController)
    let err = TranslationError.NetworkError "API Error"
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
let ``Error state: MouseOverText transitions to Hovering and starts timer`` () =
    let state = AppState.Error (TranslationError.NetworkError "API Error")
    let event = Event.MouseOverText dummyTarget1
    let nextState, cmds = update state event dummyConfig
    
    match nextState with
    | AppState.Hovering (target, _) -> target |> should equal dummyTarget1
    | _ -> failwith "Expected Hovering state"
    
    cmds |> should equal [ Cmd.StartTimer (dummyTarget1, 500) ]

[<Fact>]
let ``Error state: MouseLeave transitions to Idle and emits no commands`` () =
    let state = AppState.Error (TranslationError.NetworkError "API Error")
    let event = Event.MouseLeave
    let nextState, cmds = update state event dummyConfig
    
    nextState |> should equal AppState.Idle
    cmds |> should be Empty
