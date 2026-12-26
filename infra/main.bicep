@description('Imagem pública da API, com a tag do commit.')
param image string

@description('Origem do site, a única que o navegador pode usar para ler a API.')
param webOrigin string

@secure()
param databaseConnectionString string

param location string = resourceGroup().location

// Sem Log Analytics, que é cobrado por GB: os logs ficam só na transmissão ao vivo do portal.
resource environment 'Microsoft.App/managedEnvironments@2025-07-01' = {
  name: 'volumetra'
  location: location
  properties: {
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

resource api 'Microsoft.App/containerApps@2025-07-01' = {
  name: 'volumetra-api'
  location: location
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        allowInsecure: false
      }
      secrets: [
        {
          name: 'database'
          value: databaseConnectionString
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: image
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            {
              name: 'ConnectionStrings__Database'
              secretRef: 'database'
            }
            {
              name: 'Cors__AllowedOrigins__0'
              value: webOrigin
            }
          ]
          // Nenhuma sonda usa /health/ready: ela consulta o banco e o impediria de dormir.
          probes: [
            for type in ['Startup', 'Liveness', 'Readiness']: {
              type: type
              httpGet: {
                path: '/health/live'
                port: 8080
              }
              periodSeconds: type == 'Startup' ? 2 : 30
              failureThreshold: type == 'Startup' ? 10 : 3
            }
          ]
        }
      ]
      // Zero réplicas sem uso e no máximo uma: o teto de custo é este.
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
}

output apiUrl string = 'https://${api.properties.configuration.ingress.fqdn}'
