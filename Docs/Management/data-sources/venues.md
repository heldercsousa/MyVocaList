# Venue address and picture

**Sources:** OpenStreetMap, shown with Leaflet, with Nominatim for addresses. A picture comes from what the place names: a Wikidata entry, a Commons file or an image address. Google Maps was rejected because its terms forbid storing names and addresses.

**Specs:** [pick the place on a map](../BusinessFeatures/venues/changes/2026-11-14-venue-form-pick-the-place-on-a-map-to-fill-address-and-name/README.md), [venue picture](../BusinessFeatures/venues/changes/2026-11-14-venue-picture-leading-image-on-list-rows-add-replace-and-remove-in-the-form/requirements.md)

**Code:** `Services/Places/NominatimGeocodingProvider.cs`, `Services/Places/NominatimAddressMapper.cs`

## Terms and risks

- Nominatim usage policy and OpenStreetMap attribution: to check in the legal review.
- Venue pictures are saved on the device; their licence and credit: to check in the legal review.
