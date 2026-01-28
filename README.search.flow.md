# Sequence Diagram for `/api/book/search`

## Flow Overview

The `POST /api/book/search` endpoint orchestrates a search process involving:
1.  **OpenLibrary**: To find initial book candidates based on the user's query.
2.  **OpenAI**: To re-rank and filter these candidates based on relevance to the natural language query.

```mermaid
sequenceDiagram
    autonumber
    participant Client
    participant Controller as BookController
    participant OLService as OpenLibraryService
    participant OLAPI as OpenLibrary API
    participant Prompt as PromptBuilder
    participant AIService as OpenIAService
    participant AIAPI as OpenAI API

    Note over Client, Controller: Endpoint: POST /api/book/search <br/> {query:""}

    Client->>Controller: Request (Query)
    activate Controller
    
    Controller->>Controller: CleanQuery(Query)
    note right of Controller: Removes stopwords, special chars
    
    Controller->>OLService: SearchBooksAsync(cleanQuery)
    activate OLService
    
    OLService->>OLAPI: GET /search.json?q={cleanQuery}&limit={limit}
    activate OLAPI
    OLAPI-->>OLService: JSON Response (Search Results)
    deactivate OLAPI
    
    OLService-->>Controller: List<OpenLibraryDoc>
    deactivate OLService
    
    Controller->>Controller: OpenLibraryAdapter.ToEnrichedCandidates(docs)
    
    Controller->>Prompt: Build(originalQuery, candidates)
    activate Prompt
    Prompt-->>Controller: Formatted Prompt String
    deactivate Prompt
    
    Controller->>AIService: AskRankCandidates(prompt)
    activate AIService
    
    AIService->>AIAPI: CompleteChatAsync(prompt)
    activate AIAPI
    AIAPI-->>AIService: ChatCompletion (JSON Rankings)
    deactivate AIAPI
    
    AIService-->>Controller: AiRankingResponse
    deactivate AIService
    
    Controller->>Controller: IAResponseAdapter.MapRankingsToResults
    note right of Controller: Filters and Enriches final list
    
    Controller-->>Client: 200 OK (List<BookCandidate>)
    deactivate Controller
```
