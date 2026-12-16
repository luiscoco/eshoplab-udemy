# Purchase and order walkthrough

Follow the [Docker and Aspire setup](26-01-details.md). Open the [catalog](http://localhost:5180/products), add a Canyon Mug, and sign in as the development shopper if prompted. Reopen the product and add it if sign-in returned you to the catalog.

Open the basket, change the quantity, and verify that the total updates. Open checkout and inspect the server-quoted review before submitting a demo address. Watch the order timeline reach Paid and return to order history. Narrow the browser to 390 pixels and confirm you can reach every quantity control, shipping field, and link.

The local browser check saves the basket, checkout, and order evidence in the `artifacts` folder. See the [upstream orders screen](https://github.com/dotnet/eShop/blob/main/src/WebApp/Components/Pages/User/Orders.razor) for the reference application's empty state and order-list hierarchy.
