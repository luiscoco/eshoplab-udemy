# Product browsing walkthrough

Follow the [Docker and Aspire setup](26-01-details.md), then open the [catalog](http://localhost:5180/products). Select Trail or Canyon and combine the brand with a category. Choose Carry and Canyon to exercise the empty state. Open the Canyon Mug and use both image-view links. Open the Paper Desk Kit to see the unavailable purchase state.

The browser check saves the catalog and product captures to the `artifacts` folder. Product IDs, price, and availability come from Catalog. The optional gallery view is a static asset for the existing Canyon Mug fixture.

## Photography prompt

Built-in ImageGen used `fixtures/catalog/media/canyon-mug.png` as the product identity reference and produced `src/Shop.Storefront/wwwroot/images/canyon-mug-lifestyle.webp`.

> Create a separate square lifestyle photograph. Preserve the sand-colored, speckled matte stoneware mug shape, height, single broad rounded right handle, and exposed clay foot. Place it on a dark honey-oak breakfast table by a north-light window, viewed at a three-quarter angle. Add a folded muted olive linen swatch to one side. Use soft daylight and shadow, with the full mug and its handle visible. No text, logo, label, or watermark.
