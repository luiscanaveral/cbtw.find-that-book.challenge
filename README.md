# Find That Book - Semantic Search with RAG Approach

A .NET 8 Web API that performs intelligent book searches by combining OpenLibrary's vast catalog with advanced AI ranking (RAG) and local semantic analysis.

## 🚀 Overview

This project implements a smart search engine that doesn't just match keywords but understands context. It retrieves book candidates from OpenLibrary and uses Large Language Models (Gemini, DeepSeek, or OpenAI) to rank them based on relevance to the user's query. It features a robust fallback mechanism ensuring high availability even if AI services are down, by switching to a local embedding-based ranking system.

### Key Features
*   **AI-Powered Ranking**: Utilizes RAG (Retrieval Augmented Generation) to meticulously rank and explain book matches.
*   **Multi-Provider AI Support**: Seamlessly switches between Gemini, DeepSeek, OpenAI, and Ollama.
*   **Resilient Fallback System**: Automatically degrades to other AI providers or a local embedding model if the primary service fails.
*   **Non-AI "Eco" Mode**: Dedicated endpoint for searches using purely local algorithms (Regex + Embeddings) for speed and zero cost.
*   **Containerized Architecture**: Fully integrated with Docker for both the API and the Qdrant vector database.

## 🛠️ Technology Stack
*   **Core**: .NET 8, ASP.NET Core Web API
* **Database**: ~~Qdrant (Vector Database)~~

  > i tried a **CAG (Cached Augmented Generation)** approach at first glance but the vector database population requires more ~24 hours with a sample of **10%** and **10** threads working in paralel
*   **AI/ML**: 
    
    *   Google Gemini / DeepSeek / OpenAI / Ollama (LLMs)
    *   SmartComponents.LocalEmbeddings (Local embedding generation)
    * Python (Embedding Server microservice)
    
      > for local embedings generation test, there isn't a `SentenceTransformer`official release for c#
*   **DevOps**: Docker, Docker Compose
*   **Testing**: xUnit, Moq, Playwright, Postman
*   **Task Runner**: Taskfile

## ⚡ Setup & Running

### Prerequisites
*   [Docker Desktop](https://www.docker.com/products/docker-desktop)
*   [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
*   [Taskfile](https://taskfile.dev/) (optional, but recommended)

### 1. Configuration (.env)
Create a `.env` file in `backend/find-that-book-api/FindThatBook.WebApi/` with your API keys:

```env
# AI Providers
GEMINI_API_KEY=your_gemini_key
DEEPSEEK_API_KEY=your_deepseek_key
OPENAI_API_KEY=your_openai_key

# Configuration
LLM_PROVIDER=GeminiService  # Options: GeminiService, DeepSeekService, OpenIAService, OllamaService

# Ollama Configuration (if using OllamaService)
OLLAMA_API_URL=http://localhost:11434/api/chat
OLLAMA_MODEL=llama3
```

### 2. Run with Docker (Recommended)
This will start the Web API, Embedding Server, and Qdrant database.

```bash
docker compose up -d
```

### 3. Run Locally (Development)
You can use the configured Taskfile tasks ordotnet CLI:

```bash
# Using Taskfile
task run

# Manual
cd backend/find-that-book-api/FindThatBook.WebApi
dotnet run
```

## 🏗️ Architecture & Implementation

### Search Flow (`/api/book/search`)
1.  **Retrieve**: Fetches raw candidates from OpenLibrary based on the query.
2.  **Enrich**: Cleaning and formatting data for analysis.
3.  **Orchestrate**: The `AiSearchOrchestrator` selects the primary AI service.
4.  **Rank (AI)**: The LLM evaluates candidates and assigns a relevance score + explanation.
5.  **Fallback**: If the primary AI fails -> try Secondary AIs -> try Local Embeddings.

[detailed flow here](./README.search.flow.md)



### Non-AI Search Flow (`/api/book/search_no_ia`)

Designed for speed and reliability without external API costs.
1.  **Retrieve**: Fetches candidates from OpenLibrary.
2.  **Rank (Local)**: Uses `EmbeddingsService` with a 5-tier logic:
    *   Exact Title + Primary Author Match
    *   Exact Title + Contributor Match
    *   High Semantic Similarity (> 0.65)
    *   Author Name Match
    *   General Semantic Match

### Design Decisions
* **Orchestrator Pattern**: Used to manage the complexity of selecting and falling back between multiple AI providers without coupling logic to the controller.

* **Adapter Pattern**: logic like `OpenLibraryAdapter` segregates external data structures from internal domain models.

* **Local Embeddings**: Chose `SmartComponents.LocalEmbeddings` to allow for "offline" semantic search without needing a heavy python sidecar for every request, keeping the .NET footprint light but smart. Documentation https://github.com/dotnet-smartcomponents/smartcomponents/blob/main/docs/local-embeddings.md

  ```c#
  var candidates = LocalEmbedder.EmbedRange(["Soccer", "Tennis", "Swimming", "Horse riding", "Golf", "Gymnastics"]);
  var closest = LocalEmbedder.FindClosest(
      embedder.Embed("ball game"), 
      candidates, 
      maxResults: 3);
  
  Console.WriteLine(string.Join(", ", closest)); // Output: Soccer, Golf, Tennis
  ```

  

## 🧪 Testing Strategy
The project uses **xUnit** and **Moq** for unit testing.
*   **Controller Tests**: specific attention to `BookController` to ensure endpoints return correct HTTP states and data structures.
*   **Service Mocking**: External dependencies (OpenLibrary, AI Services) are mocked to test business logic in isolation.
*   **Integration tests:** after you deploy on any environment, you will able to run cases manually(postman) or automatically with `Playwright`

run tests via:
```bash
# Unit Tests
task unit-tests:run
# Automated Integration Tests
task integration-tests:run
```

## 🔮 Future Improvements
* **Code Organization:** currently the structure try to mantain the code within his porpouse but for matter of time, it requires refactoring

  *   move models and adapters classes to `Domain`project 
  *   Services might be in `Infrastructure`project

* **Static Analyzers:** install `Stylecop`, `Rosen` or some other tools to detect errors before to deploy

* **Caching**: Implement Redis to cache OpenLibrary results and AI rankings to reduce API costs and latency.

* **Hybrid Search**: Combine the Local Embedding score with the AI score for a weighted hybrid ranking.

* **User Personalization**: Rank books based on user's past search history.

* **Next Word Suggestion:** write `Markov chains` implementation based on tiltes and authors who reduced messy querys

  
