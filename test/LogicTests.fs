module HoverTrans.Tests.LogicTests

open Xunit
open FsUnit
open Domain
open Logic

[<Fact>]
let ``Dummy test for setup verification`` () =
    1 + 1 |> should equal 2
