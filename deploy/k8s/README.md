# Kubernetes manifests

Apply order:

```bash
kubectl apply -f namespace.yaml
kubectl apply -f configmap.yaml
# create real secrets from Key Vault / external-secrets - do NOT commit them
kubectl apply -f redis.yaml
kubectl apply -f identity-api.yaml -f account-api.yaml -f transaction-api.yaml -f notification-api.yaml
kubectl apply -f api-gateway.yaml
kubectl apply -f ingress.yaml
```

SQL Server is expected as Azure SQL (connection string via Key Vault).
Images must be built from each service Dockerfile and pushed to a registry
(ACR/GHCR) first; update the `image:` tags accordingly.
