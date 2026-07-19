module DomUtils

open Domain

let extractTextTarget (event: Browser.Types.MouseEvent) (unit: TargetUnit) : TextTarget option =
    None

let renderTooltip (target: TextTarget) (text: string) : unit =
    ()

let removeTooltip () : unit =
    ()
