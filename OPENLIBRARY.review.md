

the documentation says:

~20 Millions of books
~6 Millions of authors

## Process Dump Huge file

in the documentation of OpenLibrary suggest to for bulk loads use dumps instead API calls, based on amount of data (~40 Millions of Books and 14 Millions of Authors), I thought it is fair enoght. so next challenge was to handle a work with a huge file (~12GB) without unziping in it and read line by line(116 Millions of lines) to process the needed information and skipped

## Understanding OpenLibrary Schema

```mermaid
erDiagram
    WORK ||--o{ EDITION : has
    WORK ||--o{ SUBJECT : tagged_with
    WORK }o--o{ AUTHOR : written_by
    AUTHOR ||--o{ WORK : writes
    EDITION ||--o{ ISBN : identified_by
    EDITION }o--|| PUBLISHER : published_by
    EDITION }o--|| LANGUAGE : written_in

    WORK {
        string key
        string title
        string description
        string[] subjects
        int revision
    }

    EDITION {
        string key
        string title
        string publish_date
        int number_of_pages
        string format
    }

    AUTHOR {
        string key
        string name
        string bio
    }

    SUBJECT {
        string name
    }

    ISBN {
        string isbn_10
        string isbn_13
    }

    PUBLISHER {
        string name
    }

    LANGUAGE {
        string code
    }
```