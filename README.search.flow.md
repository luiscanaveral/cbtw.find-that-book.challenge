# Sequence Diagram for `/api/book/search`

## Flow Overview

The `POST /api/book/search` endpoint orchestrates a search process involving:
1.  **OpenLibrary**: To find initial book candidates based on the user's query.
2.  **OpenAI**: To re-rank and filter these candidates based on relevance to the natural language query.

### Happy path flow

```mermaid
sequenceDiagram
    autonumber
    participant Client
    participant Controller as BookController
    participant OLAPI as OpenLibrary API
    participant AIAPI as AI API

    Note over Client, Controller: Endpoint: POST /api/book/search <br/> {query:""}

    Client->>Controller: Request (Query)
    activate Controller
    
    Controller->>Controller: CleanQuery(Query)
    note right of Controller: Removes stopwords, special chars
    
    Controller->>OLAPI: GET /search.json?q={cleanQuery}&limit={limit}
    activate OLAPI
    OLAPI-->>Controller: JSON Response (Search Results)
    deactivate OLAPI
    
    Controller->>Controller: OpenLibraryAdapter.ToEnrichedCandidates(docs)
    
    Controller-->>Controller: Formatted Prompt String
    
    Controller->>AIAPI: AskRankCandidates(prompt)
    activate AIAPI
    
    
    AIAPI-->>Controller: AiRankingResponse
    deactivate AIAPI
    
    Controller->>Controller: IAResponseAdapter.MapRankingsToResults
    note right of Controller: Filters and Enriches final list
    
    Controller-->>Client: 200 OK (List<BookCandidate>)
    deactivate Controller
```



### Fallback strategy

Assumption:

- `IA Service` goes down
- `IA Service` reach butget limits



```mermaid
sequenceDiagram
    autonumber
    participant Client
    participant Controller as BookController
    participant OLAPI as OpenLibrary API
    participant EmbeddingService as Embedding Engine
    
    Note over Client, Controller: Endpoint: POST /api/book/search

    Client->>Controller: Request (Query)
    activate Controller
    
    Controller->>Controller: CleanQuery(Query)
    note right of Controller: Removes stopwords, special chars
    
    Controller->>OLAPI: GET /search.json?q={cleanQuery}&limit={limit}
    activate OLAPI
    OLAPI-->>Controller: JSON Response (Search Results)
    deactivate OLAPI
    
    Controller->>Controller: OpenLibraryAdapter.ToEnrichedCandidates(docs)
    
    Controller-->>Controller: Formatted Prompt String
    
    Controller->>AIAPI: AskRankCandidates(prompt)
    
    
    
    opt Fallback Strategy
    	activate AIAPI
      AIAPI-->>Controller: error #10060;
      deactivate AIAPI
      Controller->>EmbeddingService: Embeding Ranking
      EmbeddingService->>EmbeddingService: it makes RexExp Embedding Ranking
      EmbeddingService->>Controller: Ranking Candidates
    end
    
    Controller-->>Client: 200 OK (List<BookCandidate>)
    deactivate Controller
    
    
```

Candidates Exceptions:

- CandidatesNotFoundException
- BudgetException



