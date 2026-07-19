module Domain

type TargetUnit =
    | Sentence
    | Paragraph

type ExtensionConfig = {
    HoverDelayMs: int
    Unit: TargetUnit
}

type TextTarget = {
    OriginalText: string
    ClientX: float
    ClientY: float
    BoundingRect: float * float * float * float
}

type TranslationError =
    | NetworkError of string
    | SameLanguage

type AppState =
    | Idle
    | Hovering of target: TextTarget * timerId: int
    | Translating of target: TextTarget * abortController: obj
    | Displaying of target: TextTarget * translatedText: string
    | Error of error: TranslationError

type Event =
    | MouseOverText of target: TextTarget
    | MouseMoveText of target: TextTarget
    | MouseLeave
    | HoverTimeout of target: TextTarget
    | TranslationSuccess of target: TextTarget * translatedText: string
    | TranslationFailure of error: TranslationError
