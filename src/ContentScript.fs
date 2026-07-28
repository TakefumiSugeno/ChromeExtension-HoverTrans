module ContentScript

open Domain
open Fable.Core
open Fable.Core.JsInterop
open Browser.Dom

// アプリケーションのグローバル可変状態
let mutable currentState = AppState.Idle

// ユーザー設定のデフォルト値
let mutable currentConfig = {
    HoverDelayMs = 500
    Unit = TargetUnit.Sentence
    PreferredApi = TranslationApi.BuiltInAi
    MyMemoryEmail = ""
}

// AbortControllerを動的に生成する関数
let private createAbortController () : obj =
    emitJsExpr () "new AbortController()"

// メインイベントループ
let rec dispatch (event: Event) : unit =
    let nextState, cmds = Logic.update currentState event currentConfig
    currentState <- nextState
    
    // 発行されたコマンドを処理
    for cmd in cmds do
        executeCmd cmd

and executeCmd (cmd: Logic.Cmd) : unit =
    match cmd with
    | Logic.Cmd.None -> ()
    | Logic.Cmd.StartTimer (target, delayMs) ->
        let tId = int (window.setTimeout((fun () ->
            dispatch (Event.HoverTimeout target)
        ), delayMs))
        currentState <- AppState.Hovering (target, tId)
        
    | Logic.Cmd.CancelTimer tId ->
        window.clearTimeout(float tId)
        
    | Logic.Cmd.StartTranslation target ->
        let ac = createAbortController()
        currentState <- AppState.Translating (target, ac)
        
        async {
            let! res = Translation.fetchTranslation target.OriginalText currentConfig ac
            match currentState with
            | AppState.Translating (_, currentAc) ->
                if currentAc = ac then
                    match res with
                    | Ok translatedText ->
                        dispatch (Event.TranslationSuccess (target, translatedText))
                    | Result.Error err ->
                        dispatch (Event.TranslationFailure err)
            | _ -> ()
        }
        |> Async.StartImmediate
        
    | Logic.Cmd.CancelTranslation ac ->
        if not (isNull ac) then
            try
                ac?abort()
            with _ -> ()
            
    | Logic.Cmd.ShowTooltip (target, text, isSelection) ->
        DomUtils.renderTooltip target text isSelection false
        
    | Logic.Cmd.ShowErrorTooltip (target, message, isSelection) ->
        DomUtils.renderTooltip target message isSelection true
        
    | Logic.Cmd.HideTooltip ->
        DomUtils.removeTooltip()

// イベントハンドラ
let private handleMouseOver (e: Browser.Types.Event) =
    let mouseEvent = e :?> Browser.Types.MouseEvent
    match DomUtils.extractTextTarget mouseEvent currentConfig.Unit with
    | Some target -> dispatch (Event.MouseOverText target)
    | None -> dispatch Event.MouseLeave

let private handleMouseMove (e: Browser.Types.Event) =
    let mouseEvent = e :?> Browser.Types.MouseEvent
    match DomUtils.extractTextTarget mouseEvent currentConfig.Unit with
    | Some target -> dispatch (Event.MouseMoveText target)
    | None -> dispatch Event.MouseLeave

let private handleMouseOut (e: Browser.Types.Event) =
    dispatch Event.MouseLeave

let private handleMouseUp (e: Browser.Types.Event) =
    window.setTimeout((fun () ->
        match DomUtils.getSelectedTextTarget() with
        | Some target ->
            dispatch (Event.TextSelected target)
        | None ->
            match currentState with
            | AppState.SelectedTranslating _
            | AppState.SelectedDisplaying _ ->
                dispatch Event.SelectionCleared
            | _ -> ()
    ), 10) |> ignore

let private handleMouseDown (e: Browser.Types.Event) =
    match currentState with
    | AppState.SelectedTranslating _
    | AppState.SelectedDisplaying _ ->
        dispatch Event.SelectionCleared
    | _ -> ()

// 設定の同期とロード
let private loadConfig () =
    let chrome = window?chrome
    if not (isNull chrome) && not (isNull chrome?storage) && not (isNull chrome?storage?sync) then
        let keys = createObj [
            "hoverDelayMs" ==> currentConfig.HoverDelayMs
            "targetUnit" ==> "Sentence"
            "preferredApi" ==> "BuiltInAi"
            "myMemoryEmail" ==> ""
        ]
        chrome?storage?sync?get(keys, fun (res: obj) ->
            let hoverDelayMs = unbox res?hoverDelayMs
            let unitStr: string = unbox res?targetUnit
            let unit = 
                if unitStr = "Paragraph" then TargetUnit.Paragraph
                else TargetUnit.Sentence
            let preferredApiStr: string = unbox res?preferredApi
            let preferredApi =
                if preferredApiStr = "MyMemory" then TranslationApi.MyMemory
                else TranslationApi.BuiltInAi
            let myMemoryEmail: string = unbox res?myMemoryEmail
            currentConfig <- { 
                HoverDelayMs = hoverDelayMs 
                Unit = unit 
                PreferredApi = preferredApi
                MyMemoryEmail = if isNull myMemoryEmail then "" else myMemoryEmail
            }
        )

let private listenConfigChanges () =
    let chrome = window?chrome
    if not (isNull chrome) && not (isNull chrome?storage) && not (isNull chrome?storage?onChanged) then
        chrome?storage?onChanged?addListener(fun (changes: obj) (areaName: string) ->
            if areaName = "sync" then
                if not (isNull changes?hoverDelayMs) then
                    let newVal = unbox changes?hoverDelayMs?newValue
                    currentConfig <- { currentConfig with HoverDelayMs = newVal }
                if not (isNull changes?targetUnit) then
                    let newValStr: string = unbox changes?targetUnit?newValue
                    let newUnit = 
                        if newValStr = "Paragraph" then TargetUnit.Paragraph
                        else TargetUnit.Sentence
                    currentConfig <- { currentConfig with Unit = newUnit }
                if not (isNull changes?preferredApi) then
                    let newValStr: string = unbox changes?preferredApi?newValue
                    let newApi =
                        if newValStr = "MyMemory" then TranslationApi.MyMemory
                        else TranslationApi.BuiltInAi
                    currentConfig <- { currentConfig with PreferredApi = newApi }
                if not (isNull changes?myMemoryEmail) then
                    let newVal: string = unbox changes?myMemoryEmail?newValue
                    currentConfig <- { currentConfig with MyMemoryEmail = if isNull newVal then "" else newVal }
        )

// アプリケーション起動処理
let main () =
    // 設定ロードと監視
    loadConfig()
    listenConfigChanges()
    
    // イベントリスナーの登録
    window.addEventListener("mouseover", handleMouseOver)
    window.addEventListener("mousemove", handleMouseMove)
    window.addEventListener("mouseout", handleMouseOut)
    window.addEventListener("mouseup", handleMouseUp)
    window.addEventListener("mousedown", handleMouseDown)

#if FABLE_COMPILER
main()
#endif
