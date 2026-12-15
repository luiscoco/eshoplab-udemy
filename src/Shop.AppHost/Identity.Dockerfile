FROM quay.io/keycloak/keycloak:26.8.2
COPY --chown=keycloak:keycloak Realms/shop-realm.json /opt/keycloak/data/import/shop-realm.json
CMD ["start", "--import-realm"]
