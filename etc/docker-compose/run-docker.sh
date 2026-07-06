#!/bin/bash

if [[ ! -d certs ]]
then
    mkdir certs
    cd certs/
    if [[ ! -f localhost.pfx ]]
    then
        dotnet dev-certs https -v -ep localhost.pfx -p 5f194847-e994-4704-8011-1c453ee8dcf1 -t
    fi
    cd ../
fi

docker-compose up -d
