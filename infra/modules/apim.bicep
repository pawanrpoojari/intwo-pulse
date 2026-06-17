@description('Optional API Management front door. Defer to GA if budget is tight — the API enforces its own rate limiting meanwhile.')
param location string
param environment string
param tags object
param publisherEmail string
param publisherName string
param backendUrl string
param portalOrigin string

var apimName = 'apim-intwopulse-${environment}'

resource apim 'Microsoft.ApiManagement/service@2023-09-01-preview' = {
  name: apimName
  location: location
  tags: tags
  sku: {
    name: 'BasicV2'
    capacity: 1
  }
  properties: {
    publisherEmail: publisherEmail
    publisherName: publisherName
    virtualNetworkType: 'None'
  }
}

resource api 'Microsoft.ApiManagement/service/apis@2023-09-01-preview' = {
  parent: apim
  name: 'intwo-pulse-v1'
  properties: {
    displayName: 'Intwo Pulse API'
    path: 'pulse'
    protocols: [
      'https'
    ]
    subscriptionRequired: false
    serviceUrl: backendUrl
  }
}

resource corsPolicy 'Microsoft.ApiManagement/service/apis/policies@2023-09-01-preview' = {
  parent: api
  name: 'policy'
  properties: {
    value: '<policies><inbound><base /><cors allow-credentials="true"><allowed-origins><origin>${portalOrigin}</origin></allowed-origins><allowed-methods><method>GET</method><method>POST</method><method>PUT</method><method>DELETE</method><method>OPTIONS</method></allowed-methods><allowed-headers><header>*</header></allowed-headers></cors><rate-limit-by-key calls="300" renewal-period="60" counter-key="@(context.Request.Headers.GetValueOrDefault(&quot;Authorization&quot;,&quot;&quot;).AsJwt()?.Claims.GetValueOrDefault(&quot;oid&quot;, &quot;anonymous&quot;))" /></inbound><backend><base /></backend><outbound><base /></outbound><on-error><base /></on-error></policies>'
    format: 'xml'
  }
}

output apimName string = apim.name
output apimGatewayUrl string = apim.properties.gatewayUrl
