module HoverTrans.Tests.DomUtilsTests

open Xunit
open FsUnit
open Domain

[<Fact>]
let ``DomUtils: extractTextTarget test placeholder`` () =
    let result = true
    result |> should be True
