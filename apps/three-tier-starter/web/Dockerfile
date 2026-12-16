FROM node AS build

WORKDIR /app

COPY package.json ./

RUN npm install

COPY --from_build node_modules ./

EXPOSE 5173

RUN ["npm", "run", "dev"]