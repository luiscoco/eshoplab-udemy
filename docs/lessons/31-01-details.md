# Storefront walkthrough

Follow the [Docker and Aspire setup](26-01-details.md). Open the [storefront](http://localhost:5180/) and use the Drinkware, Carry, or Stationery links. Each opens the corresponding category in the catalog.

Try a 390-pixel viewport in the browser's responsive tools. The photo and content stack, the header links still fit, and keyboard focus reveals the skip link. Press Enter to jump to the main content. The local browser check saves desktop and phone captures to the `artifacts` folder.

The reference application's [WebApp pages](https://github.com/dotnet/eShop/tree/main/src/WebApp/Components/Pages) show how catalog, item, cart, checkout, and account screens form a shopping journey.

## Photography prompt

Built-in ImageGen produced `src/Shop.Storefront/wwwroot/images/lakeside-gear.webp`.

> Original landscape storefront editorial photograph. A weathered pale stone ledge above a misty wooded lake, an unbranded deep forest green canvas daypack upright next to a stainless trail flask and a single small glazed ceramic camp mug. Realistic materials, morning light from the lower left, dark olive pine ridge and lake softened behind. Place the objects at the center-right with breathing room on all edges for responsive crops. Muted green, charcoal, and clay. No labels, people, typography, logos, UI, or watermark.
