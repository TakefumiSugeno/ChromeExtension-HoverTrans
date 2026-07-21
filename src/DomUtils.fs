module DomUtils

open Domain
open Fable.Core.JsInterop
open Browser.Dom

// センテンスを抽出するヘルパー関数
let private getSentenceAtOffset (text: string) (offset: int) : string =
    if System.String.IsNullOrEmpty(text) || offset < 0 || offset >= text.Length then
        ""
    else
        // 区切り文字の定義
        let delimiters = [| '.'; '!'; '?'; '。'; '！'; '？'; '\r'; '\n' |]
        
        // 左方向に走査して開始位置を見つける
        let mutable startIdx = offset
        while startIdx > 0 && not (Array.contains text.[startIdx - 1] delimiters) do
            startIdx <- startIdx - 1
            
        // 右方向に走査して終了位置を見つける
        let mutable endIdx = offset
        while endIdx < text.Length - 1 && not (Array.contains text.[endIdx] delimiters) do
            endIdx <- endIdx + 1
            
        // 末尾の区切り文字を含める
        let length = endIdx - startIdx + 1
        let sentence = text.Substring(startIdx, length).Trim()
        sentence

let extractTextTarget (event: Browser.Types.MouseEvent) (unit: TargetUnit) : TextTarget option =
    let clientX = event.clientX
    let clientY = event.clientY
    
    // caretRangeFromPointを使ってカーソル位置のテキストノードを取得
    // caretRangeFromPointはDocumentの動的プロパティとしてアクセス
    let hasCaretRange = not (isNull (document?caretRangeFromPoint))
    if not hasCaretRange then
        None
    else
        let range = document?caretRangeFromPoint(clientX, clientY)
        if isNull range then
            None
        else
            let node: Browser.Types.Node = unbox range?startContainer
            let offset: int = unbox range?startOffset
            
            if isNull node || node.nodeType <> 3.0 then // TEXT_NODE (3)
                None
            else
                let textContent = node.textContent
                if System.String.IsNullOrWhiteSpace(textContent) then
                    None
                else
                    match unit with
                    | TargetUnit.Sentence ->
                        let sentence = getSentenceAtOffset textContent offset
                        if System.String.IsNullOrWhiteSpace(sentence) then
                            None
                        else
                            // 親要素の矩形を取得
                            let parentEl = node.parentElement
                            if isNull parentEl then
                                None
                            else
                                let rect = parentEl.getBoundingClientRect()
                                Some {
                                    OriginalText = sentence
                                    ClientX = clientX
                                    ClientY = clientY
                                    BoundingRect = (rect.left, rect.top, rect.width, rect.height)
                                }
                    | TargetUnit.Paragraph ->
                        let parentEl = node.parentElement
                        if isNull parentEl then
                            None
                        else
                            let paragraph = parentEl.innerText.Trim()
                            if System.String.IsNullOrWhiteSpace(paragraph) then
                                None
                            else
                                let rect = parentEl.getBoundingClientRect()
                                Some {
                                    OriginalText = paragraph
                                    ClientX = clientX
                                    ClientY = clientY
                                    BoundingRect = (rect.left, rect.top, rect.width, rect.height)
                                }

let renderTooltip (target: TextTarget) (text: string) (isSelection: bool) (isError: bool) : unit =
    let tooltip = 
        let el = document.getElementById("hover-trans-tooltip")
        if not (isNull el) then
            el
        else
            let div = document.createElement("div")
            div.id <- "hover-trans-tooltip"
            div.className <- "hover-trans-tooltip"
            document.body.appendChild(div) |> ignore
            div

    tooltip.innerText <- text
    if isError then
        tooltip.classList.add("error")
    else
        tooltip.classList.remove("error")
    tooltip?style?display <- "block"
    tooltip?style?opacity <- "1"

    let tooltipWidth = tooltip.offsetWidth
    let tooltipHeight = tooltip.offsetHeight

    let mutable left = 0.0
    let mutable top = 0.0

    if isSelection then
        left <- target.ClientX - (tooltipWidth / 2.0)
        top <- target.ClientY + 5.0
        
        let (rectLeft, rectTop, rectWidth, rectHeight) = target.BoundingRect
        if top + tooltipHeight > window.innerHeight then
            top <- rectTop - tooltipHeight - 5.0
    else
        left <- target.ClientX + 15.0
        top <- target.ClientY + 15.0

        if left + tooltipWidth > window.innerWidth then
            left <- target.ClientX - tooltipWidth - 15.0

        if top + tooltipHeight > window.innerHeight then
            top <- target.ClientY - tooltipHeight - 15.0

    left <- System.Math.Max(5.0, left)
    top <- System.Math.Max(5.0, top)

    tooltip?style?left <- sprintf "%fpx" left
    tooltip?style?top <- sprintf "%fpx" top

let removeTooltip () : unit =
    let el = document.getElementById("hover-trans-tooltip")
    if not (isNull el) then
        el.parentElement.removeChild(el) |> ignore

let getSelectedTextTarget () : TextTarget option =
    let selection = window.getSelection()
    if isNull selection || selection.rangeCount <= 0 then
        None
    else
        let selectedText = selection.toString().Trim()
        if System.String.IsNullOrWhiteSpace(selectedText) then
            None
        else
            let range = selection.getRangeAt(0)
            let rect = range.getBoundingClientRect()
            Some {
                OriginalText = selectedText
                ClientX = rect.left + (rect.width / 2.0)
                ClientY = rect.bottom
                BoundingRect = (rect.left, rect.top, rect.width, rect.height)
            }
