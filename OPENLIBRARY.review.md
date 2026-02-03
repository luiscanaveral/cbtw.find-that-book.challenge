



## Process Dump  file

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

## Assumtiops

  - **first author** in the list is the **primary author** and others are **contributors**

  - we dont need to enich the json for endpoint `search`with other calls because we can filter/ask for more in

    ```
    curl https://openlibrary.org/search.json?q=hobbit&fields=key,title,subtitle,author_name,author_key,first_publish_year,publisher,cover_i
    ```

    

  - `publisher` field has many values for some json docs, so I skipped because will increase the token creation and the cost of each prompt



## Resources

- developer doc https://openlibrary.org/dev/docs/api/search
- field descriptions in https://github.com/internetarchive/openlibrary/blob/b4afa14b0981ae1785c26c71908af99b879fa975/openlibrary/plugins/worksearch/schemes/works.py#L38-L91
- https://openlibrary.org/dev/docs/api/search